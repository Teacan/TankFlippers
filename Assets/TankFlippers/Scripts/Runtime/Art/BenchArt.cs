using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Meshes for the pieces a device comes apart into on the repair bench, plus their grime and their damage.
    /// Every piece is built lying on the mat, origin at the bottom centre.</summary>
    public static class BenchArt
    {
        static readonly Dictionary<PieceKind, Mesh> pieces = new Dictionary<PieceKind, Mesh>();
        static readonly Dictionary<PieceKind, Mesh> grime = new Dictionary<PieceKind, Mesh>();
        static readonly Dictionary<PieceKind, Mesh> damage = new Dictionary<PieceKind, Mesh>();
        static Mesh pad;

        static Color32 C(string h) => Mats.C32(h);

        public static Mesh Piece(PieceKind k)
        {
            if (pieces.TryGetValue(k, out var m)) return m;
            var b = new MB();
            Build(b, k);
            m = b.ToMesh("piece_" + k);
            pieces[k] = m;
            return m;
        }

        static void OpenBox(MB b, Vector3 size, float wall, Color32 c, Color32 inner)
        {
            b.Box(new Vector3(0, wall * 0.5f, 0), new Vector3(size.x, wall, size.z), inner);
            b.Box(new Vector3(0, size.y * 0.5f, size.z * 0.5f - wall * 0.5f), new Vector3(size.x, size.y, wall), c);
            b.Box(new Vector3(0, size.y * 0.5f, -size.z * 0.5f + wall * 0.5f), new Vector3(size.x, size.y, wall), c);
            b.Box(new Vector3(size.x * 0.5f - wall * 0.5f, size.y * 0.5f, 0), new Vector3(wall, size.y, size.z - wall * 2), c);
            b.Box(new Vector3(-size.x * 0.5f + wall * 0.5f, size.y * 0.5f, 0), new Vector3(wall, size.y, size.z - wall * 2), c);
        }

        static void LyingX(MB b, Vector3 at, float len, float r, Color32 c, int seg = 14)
        {
            b.Push(at + new Vector3(-len * 0.5f, r, 0), Quaternion.Euler(0, 0, -90));
            b.Cylinder(Vector3.zero, len, r, r, seg, c);
            b.Pop();
        }

        static void Build(MB b, PieceKind k)
        {
            Color32 plastic = C("3a4a5a"), dark = C("22262c"), white = C("eeeeea"), copper = C("d8823a"), chrome = C("c8ccd4"),
                rubber = C("2a2a2e"), pcb = C("2f8a4a"), glass = C("cfeef6"), red = C("e04848"), blue = C("4a8ac8"), yellow = C("f4c840");
            switch (k)
            {
                case PieceKind.FilterBox:
                    OpenBox(b, new Vector3(0.24f, 0.17f, 0.14f), 0.01f, plastic, C("2c3844"));
                    b.Box(new Vector3(0, 0.15f, -0.08f), new Vector3(0.2f, 0.02f, 0.03f), plastic); // hang-on lip
                    b.Box(new Vector3(0.06f, 0.09f, 0.071f), new Vector3(0.06f, 0.02f, 0.004f), C("60c0ff"));
                    break;
                case PieceKind.Motor:
                    b.Cylinder(Vector3.zero, 0.045f, 0.04f, 0.04f, 16, C("8a8f98"));
                    b.Torus(new Vector3(0, 0.024f, 0), 0.041f, 0.009f, 18, 6, copper);
                    b.Cylinder(new Vector3(0, 0.045f, 0), 0.03f, 0.005f, 0.005f, 8, chrome);
                    b.Box(new Vector3(0.045f, 0.012f, 0), new Vector3(0.02f, 0.018f, 0.014f), dark);
                    break;
                case PieceKind.Impeller:
                    b.Cylinder(Vector3.zero, 0.022f, 0.014f, 0.014f, 12, C("6a6e76"));
                    b.Cylinder(new Vector3(0, 0.022f, 0), 0.016f, 0.012f, 0.009f, 12, white);
                    for (int i = 0; i < 6; i++)
                    {
                        b.Push(new Vector3(0, 0.03f, 0), Quaternion.Euler(0, i * 60f, 0));
                        b.Box(new Vector3(0.03f, 0, 0), new Vector3(0.034f, 0.02f, 0.004f), white);
                        b.Pop();
                    }
                    break;
                case PieceKind.Sponge:
                    b.RoundBox(new Vector3(0, 0.035f, 0), new Vector3(0.2f, 0.07f, 0.11f), 0.012f, C("4a7ad8"));
                    for (int i = 0; i < 18; i++)
                    {
                        float x = -0.085f + (i % 6) * 0.034f, z = -0.04f + (i / 6) * 0.04f;
                        b.Sphere(new Vector3(x, 0.07f, z), new Vector3(0.006f, 0.003f, 0.006f), C("2e58b0"), 3, 5);
                    }
                    break;
                case PieceKind.Seal:
                    b.Torus(new Vector3(0, 0.006f, 0), 0.07f, 0.006f, 36, 6, rubber);
                    break;
                case PieceKind.IntakeTube:
                    b.Push(new Vector3(0, 0.013f, -0.09f), Quaternion.Euler(90, 0, 0));
                    b.Cylinder(Vector3.zero, 0.15f, 0.012f, 0.012f, 12, C("b8c0c8"));
                    b.Cylinder(new Vector3(0, 0.15f, 0), 0.035f, 0.018f, 0.018f, 12, C("6a7480"));
                    for (int i = 0; i < 6; i++)
                        b.Box(new Vector3(0, 0.158f + i * 0.0045f, 0.0f), new Vector3(0.038f, 0.0016f, 0.038f), dark);
                    b.Pop();
                    break;
                case PieceKind.Lid:
                    b.RoundBox(new Vector3(0, 0.012f, 0), new Vector3(0.25f, 0.024f, 0.15f), 0.008f, C("2e3640"));
                    b.Box(new Vector3(0, 0.025f, 0.03f), new Vector3(0.14f, 0.003f, 0.02f), C("60c0ff"));
                    b.Box(new Vector3(-0.08f, 0.026f, -0.03f), new Vector3(0.03f, 0.006f, 0.03f), dark);
                    break;
                case PieceKind.GlassTube:
                    LyingX(b, Vector3.zero, 0.28f, 0.026f, glass, 16);
                    b.Push(new Vector3(-0.14f, 0.026f, 0), Quaternion.Euler(0, 0, 90));
                    b.Sphere(Vector3.zero, 0.026f, glass, 6, 12);
                    b.Pop();
                    break;
                case PieceKind.Coil:
                    {
                        var path = new List<Vector3>();
                        var rad = new List<float>();
                        for (int i = 0; i <= 120; i++)
                        {
                            float t = i / 120f, a = t * Mathf.PI * 2f * 14f;
                            path.Add(new Vector3(-0.1f + t * 0.2f, 0.016f + Mathf.Sin(a) * 0.012f, Mathf.Cos(a) * 0.012f));
                            rad.Add(0.0022f);
                        }
                        b.Tube(path, rad, 5, copper);
                        LyingX(b, new Vector3(0, 0.009f, 0), 0.22f, 0.007f, white, 8);
                        break;
                    }
                case PieceKind.Thermostat:
                    b.Box(new Vector3(0, 0.01f, 0), new Vector3(0.05f, 0.02f, 0.024f), white);
                    b.Box(new Vector3(0.035f, 0.016f, 0), new Vector3(0.03f, 0.003f, 0.012f), copper);
                    b.Box(new Vector3(0.035f, 0.019f, 0), new Vector3(0.03f, 0.003f, 0.012f), chrome);
                    b.Box(new Vector3(-0.03f, 0.008f, 0.006f), new Vector3(0.02f, 0.003f, 0.003f), red);
                    break;
                case PieceKind.SuctionCups:
                    foreach (var x in new[] { -0.06f, 0.06f })
                    {
                        b.Cone(new Vector3(x, 0, 0), 0.014f, 0.022f, 14, C("bfe4d4"));
                        b.Torus(new Vector3(x, 0.016f, 0), 0.008f, 0.0035f, 12, 5, C("9ccab8"));
                    }
                    break;
                case PieceKind.HeaterCap:
                    LyingX(b, Vector3.zero, 0.05f, 0.03f, dark, 16);
                    b.Cylinder(new Vector3(0.005f, 0.058f, 0), 0.012f, 0.014f, 0.014f, 12, red);
                    b.Box(new Vector3(0.005f, 0.071f, 0.006f), new Vector3(0.003f, 0.002f, 0.012f), white);
                    break;
                case PieceKind.Cable:
                    for (int i = 0; i < 3; i++) b.Torus(new Vector3(0, 0.005f + i * 0.008f, 0), 0.045f - i * 0.004f, 0.004f, 22, 5, rubber);
                    b.Box(new Vector3(0.07f, 0.012f, 0), new Vector3(0.03f, 0.022f, 0.036f), C("ececec"));
                    foreach (var z in new[] { -0.008f, 0.008f })
                        b.Box(new Vector3(0.093f, 0.012f, z), new Vector3(0.018f, 0.004f, 0.003f), chrome);
                    break;
                case PieceKind.LightBar:
                    b.Box(new Vector3(0, 0.003f, 0), new Vector3(0.34f, 0.006f, 0.07f), C("2a2e35"));
                    foreach (var z in new[] { -0.032f, 0.032f })
                        b.Box(new Vector3(0, 0.017f, z), new Vector3(0.34f, 0.034f, 0.006f), C("3a3f48"));
                    foreach (var x in new[] { -0.172f, 0.172f })
                        b.Box(new Vector3(x, 0.017f, 0), new Vector3(0.008f, 0.036f, 0.074f), C("55606a"));
                    break;
                case PieceKind.Board:
                    b.Box(new Vector3(0, 0.003f, 0), new Vector3(0.3f, 0.006f, 0.04f), pcb);
                    for (int i = 0; i < 4; i++)
                        b.Box(new Vector3(-0.1f + i * 0.065f, 0.008f, -0.006f), new Vector3(0.022f, 0.005f, 0.014f), dark);
                    foreach (var x in new[] { -0.125f, 0.13f })
                        b.Cylinder(new Vector3(x, 0.006f, 0.008f), 0.016f, 0.006f, 0.006f, 10, C("3050a0"));
                    b.Torus(new Vector3(0.09f, 0.01f, 0.01f), 0.007f, 0.003f, 10, 5, yellow);
                    break;
                case PieceKind.LedStrip:
                    b.Box(new Vector3(0, 0.002f, 0), new Vector3(0.3f, 0.004f, 0.026f), white);
                    for (int i = 0; i < 10; i++)
                        b.Box(new Vector3(-0.135f + i * 0.03f, 0.005f, 0), new Vector3(0.012f, 0.003f, 0.012f), Mats.Glow(C("fff2b0")));
                    break;
                case PieceKind.Lens:
                    b.Box(new Vector3(0, 0.004f, 0), new Vector3(0.33f, 0.008f, 0.06f), C("e4f4ff"));
                    for (int i = 0; i < 8; i++)
                        b.Box(new Vector3(-0.14f + i * 0.04f, 0.0085f, 0), new Vector3(0.004f, 0.001f, 0.05f), C("c8e0f0"));
                    break;
                case PieceKind.PumpBox:
                    OpenBox(b, new Vector3(0.16f, 0.064f, 0.11f), 0.008f, blue, C("365f8a"));
                    b.Push(new Vector3(0.086f, 0.03f, 0.03f), Quaternion.Euler(0, 0, -90));
                    b.Cylinder(Vector3.zero, 0.02f, 0.006f, 0.005f, 10, white);
                    b.Pop();
                    break;
                case PieceKind.Magnet:
                    b.Box(new Vector3(-0.012f, 0.009f, 0), new Vector3(0.024f, 0.018f, 0.02f), red);
                    b.Box(new Vector3(0.012f, 0.009f, 0), new Vector3(0.024f, 0.018f, 0.02f), C("3a6ad8"));
                    b.Box(new Vector3(0, 0.0185f, 0), new Vector3(0.05f, 0.002f, 0.022f), chrome);
                    break;
                case PieceKind.Diaphragm:
                    b.Cylinder(Vector3.zero, 0.007f, 0.032f, 0.03f, 18, rubber);
                    b.Cylinder(new Vector3(0, 0.007f, 0), 0.008f, 0.01f, 0.008f, 10, C("444448"));
                    b.Box(new Vector3(-0.025f, 0.012f, 0), new Vector3(0.04f, 0.004f, 0.006f), chrome);
                    break;
                case PieceKind.Valve:
                    b.Cylinder(Vector3.zero, 0.02f, 0.012f, 0.012f, 12, white);
                    b.Cylinder(new Vector3(0, 0.02f, 0), 0.003f, 0.016f, 0.016f, 12, rubber);
                    b.Cylinder(new Vector3(0.016f, 0.006f, 0), 0.01f, 0.004f, 0.004f, 8, white);
                    break;
                case PieceKind.PumpLid:
                    b.RoundBox(new Vector3(0, 0.009f, 0), new Vector3(0.166f, 0.018f, 0.116f), 0.007f, C("3a7aa8"));
                    for (int i = 0; i < 5; i++)
                        b.Box(new Vector3(-0.04f + i * 0.02f, 0.0185f, 0.02f), new Vector3(0.006f, 0.002f, 0.05f), dark);
                    break;
                case PieceKind.SkimBody:
                    b.Cylinder(Vector3.zero, 0.006f, 0.07f, 0.07f, 22, C("b8c0c8"));
                    b.Cylinder(new Vector3(0, 0.006f, 0), 0.214f, 0.07f, 0.07f, 22, C("d8dde2"), false);
                    b.Torus(new Vector3(0, 0.22f, 0), 0.07f, 0.004f, 22, 5, C("a0a8b0"));
                    break;
                case PieceKind.SkimCup:
                    b.Cylinder(Vector3.zero, 0.07f, 0.066f, 0.085f, 22, C("cfe6ee"));
                    b.Cylinder(new Vector3(0, 0.07f, 0), 0.01f, 0.087f, 0.087f, 22, C("3a3f48"));
                    break;
            }
        }

        /// <summary>Brown and green gunk on top of a piece (scaled by how dirty it still is).</summary>
        public static Mesh Grime(PieceKind k)
        {
            if (grime.TryGetValue(k, out var m)) return m;
            var bd = Piece(k).bounds;
            var b = new MB();
            var rng = new System.Random(31 + (int)k * 17);
            Color32 g1 = C("5a4a2a"), g2 = C("4a6a2a"), g3 = C("3a3020");
            int n = 7 + (int)(bd.size.x * 40f);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(bd.min.x, bd.max.x, (float)rng.NextDouble());
                float z = Mathf.Lerp(bd.min.z, bd.max.z, (float)rng.NextDouble());
                float r = Mathf.Max(0.008f, Mathf.Min(bd.size.x, bd.size.z) * (0.16f + 0.2f * (float)rng.NextDouble()));
                var col = i % 3 == 0 ? g2 : i % 3 == 1 ? g1 : g3;
                b.Sphere(new Vector3(x, bd.max.y - r * 0.15f, z), new Vector3(r, r * 0.35f, r * 0.9f), col, 4, 7);
            }
            for (int i = 0; i < n / 2; i++) // drips down the sides
            {
                bool sx = rng.NextDouble() < 0.5;
                float u = (float)rng.NextDouble();
                var p = sx ? new Vector3(rng.NextDouble() < 0.5 ? bd.min.x : bd.max.x, Mathf.Lerp(bd.min.y, bd.max.y, 0.4f + 0.5f * u),
                    Mathf.Lerp(bd.min.z, bd.max.z, (float)rng.NextDouble()))
                    : new Vector3(Mathf.Lerp(bd.min.x, bd.max.x, (float)rng.NextDouble()),
                        Mathf.Lerp(bd.min.y, bd.max.y, 0.4f + 0.5f * u), rng.NextDouble() < 0.5 ? bd.min.z
                            : bd.max.z);
                float r = Mathf.Max(0.006f, bd.size.y * 0.22f);
                b.Sphere(p, new Vector3(r * 0.8f, r * 1.4f, r * 0.8f), i % 2 == 0 ? g1 : g2, 4, 6);
            }
            m = b.ToMesh("grime_" + k);
            grime[k] = m;
            return m;
        }

        /// <summary>What's wrong with it: cracks, scorch marks or a tear.</summary>
        public static Mesh Damage(PieceKind k)
        {
            if (damage.TryGetValue(k, out var m)) return m;
            var bd = Piece(k).bounds;
            var b = new MB();
            var look = Bench.Look(k);
            float top = bd.max.y + 0.0012f;
            if (k == PieceKind.Impeller)
            {
                // one blade snapped off short, the stump jagged
                b.Push(new Vector3(0, 0.03f, 0), Quaternion.Euler(0, 0, 0));
                b.Box(new Vector3(0.03f, 0, 0), new Vector3(0.036f, 0.022f, 0.006f), C("1a1a1a"));
                b.Pop();
                b.Box(new Vector3(0.02f, 0.03f, 0.012f), new Vector3(0.012f, 0.024f, 0.007f), C("f0f0ec"));
            }
            else if (look == DefectLook.Crack)
            {
                var rng = new System.Random(7 + (int)k);
                for (int c = 0; c < 2; c++)
                {
                    float x = Mathf.Lerp(bd.min.x, bd.max.x, 0.25f + 0.5f * (float)rng.NextDouble()), z = bd.min.z + bd.size.z * 0.1f;
                    float seg = bd.size.z * 0.8f / 5f;
                    for (int i = 0; i < 5; i++)
                    {
                        float nx = x + ((float)rng.NextDouble() - 0.5f) * seg * 1.6f, nz = z + seg;
                        var a = new Vector3(x, top, z);
                        var e = new Vector3(nx, top, nz);
                        var mid = (a + e) * 0.5f;
                        var d = e - a;
                        b.Push(mid, Quaternion.LookRotation(d.normalized, Vector3.up));
                        b.Box(Vector3.zero, new Vector3(0.0028f, 0.0014f, d.magnitude + 0.002f), C("141414"));
                        b.Pop();
                        x = nx;
                        z = nz;
                    }
                }
            }
            else if (look == DefectLook.Scorch)
            {
                float r = Mathf.Min(bd.size.x, bd.size.z) * 0.45f;
                var c = new Vector3(bd.center.x + bd.size.x * 0.15f, top, bd.center.z);
                b.Sphere(c, new Vector3(r, 0.0016f, r * 0.8f), C("1c1612"), 3, 10);
                b.Sphere(c + new Vector3(r * 0.2f, 0.001f, 0), new Vector3(r * 0.55f, 0.0016f, r * 0.45f), C("0c0a08"), 3, 8);
                if (k == PieceKind.LedStrip) for (int i = 3; i < 7; i++)
                    b.Box(new Vector3(-0.135f + i * 0.03f, 0.0068f, 0), new Vector3(0.013f, 0.002f, 0.013f), C("3a3226"));
                // the capacitor popped its top
                if (k == PieceKind.Board) b.Cylinder(new Vector3(0.13f, 0.022f, 0.008f), 0.006f, 0.0075f, 0.004f, 8, C("c8b8a0"));
            }
            else // tear
            {
                var a = new Vector3(bd.min.x + bd.size.x * 0.3f, top, bd.center.z - bd.size.z * 0.35f);
                var e = new Vector3(bd.min.x + bd.size.x * 0.62f, top, bd.center.z + bd.size.z * 0.3f);
                if (k == PieceKind.Seal || k == PieceKind.Cable)
                {
                    a = new Vector3(0.062f, 0.006f, -0.012f);
                    e = new Vector3(0.078f, 0.006f, 0.012f);
                }
                var d = e - a;
                b.Push((a + e) * 0.5f, Quaternion.LookRotation(d.normalized, Vector3.up));
                b.Box(Vector3.zero, new Vector3(Mathf.Max(0.006f, bd.size.y * 0.25f), Mathf.Max(0.004f, bd.size.y * 0.6f), d.magnitude),
                    C("120e0c"));
                b.Pop();
                if (k == PieceKind.Cable) foreach (var z in new[] { -0.005f, 0.005f })
                    b.Box(new Vector3(0.07f, 0.009f, z), new Vector3(0.016f, 0.0016f, 0.0016f), C("d8823a"));
            }
            m = b.ToMesh("damage_" + k);
            damage[k] = m;
            return m;
        }

        /// <summary>A glowing pad where a scrapped piece is missing, with a "+" on it.</summary>
        public static Mesh Pad()
        {
            if (pad != null) return pad;
            var b = new MB();
            var g = Mats.Glow(C("ffd040"));
            b.Torus(new Vector3(0, 0.002f, 0), 0.07f, 0.004f, 32, 4, g);
            b.Box(new Vector3(0, 0.003f, 0), new Vector3(0.05f, 0.003f, 0.012f), g);
            b.Box(new Vector3(0, 0.003f, 0), new Vector3(0.012f, 0.003f, 0.05f), g);
            pad = b.ToMesh("bench_pad");
            return pad;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The parts all hand tools share (rubber grips, soft blocks, bristles, clear plastic), so the tool in the hand
    /// (<see cref="ToolArt"/>) and the same tool at work in the world (<see cref="GearArt"/>) are one and the same thing.
    /// Few, big, soft shapes: the ink outline draws every edge. Clear parts go into their own MB (material
    /// <see cref="Mats.Clear"/>, vertex alpha = opacity).</summary>
    public static class ToolKit
    {
        static Color32 C(string h) => Mats.C32(h);
        public static readonly Color32 Rubber = C("2e3448"), Steel = C("cdd5de"), Brass = C("e8b84a"), Cream = C("f6efdf"),
            Chalk = C("fbfaf5");

        public static Color32 Accent(int tier) => tier >= 3 ? C("ffd040") : tier == 2 ? C("40e0ff") : C("ff6a3a");
        public static Color32 A(Color32 c, byte a) => new Color32(c.r, c.g, c.b, a);

        static void QuadN(MB mb, int a, int b, int c, int d)
        {
            var V = mb.V;
            var g = Vector3.Cross(V[b] - V[a], V[c] - V[a]) + Vector3.Cross(V[c] - V[a], V[d] - V[a]);
            if (Vector3.Dot(g, mb.N[a] + mb.N[c]) >= 0) { mb.Tri(a, b, c); mb.Tri(a, c, d); }
            else { mb.Tri(a, c, b); mb.Tri(a, d, c); }
        }

        /// <summary>A soft block along z: every ring is (z, half width, half height), the cross-section a rounded rectangle
        /// (`pow` 2 = ellipse, 6 = nearly square), `wave` scallops its edge. Smooth normals, flat caps.</summary>
        public static void Loft(MB mb, IList<Vector3> rings, Color32 c, float pow = 4f, int seg = 28, float wave = 0f, int waves = 10)
        {
            int n = rings.Count;
            var P = new Vector3[n, seg];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < seg; i++)
                {
                    float a = (i + 0.5f) / seg * Mathf.PI * 2f, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float k = Mathf.Pow(Mathf.Pow(Mathf.Abs(cs), pow) + Mathf.Pow(Mathf.Abs(sn), pow), -1f / pow)
                        * (1f + wave * Mathf.Cos(a * waves));
                    P[j, i] = new Vector3(cs * k * rings[j].y, sn * k * rings[j].z, rings[j].x);
                }
            int s = mb.V.Count;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < seg; i++)
                {
                    var du = P[j, (i + 1) % seg] - P[j, (i + seg - 1) % seg];
                    var dv = P[Mathf.Min(n - 1, j + 1), i] - P[Mathf.Max(0, j - 1), i];
                    var nn = Vector3.Cross(du, dv).normalized;
                    var p = P[j, i];
                    if (nn.x * p.x + nn.y * p.y < 0) nn = -nn;
                    mb.Vert(p, nn, new Vector2(i / (float)seg, j / (float)Mathf.Max(1, n - 1)), c);
                }
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int i2 = (i + 1) % seg;
                    QuadN(mb, s + j * seg + i, s + (j + 1) * seg + i, s + (j + 1) * seg + i2, s + j * seg + i2);
                }
            for (int e = 0; e < 2; e++)
            {
                int j = e == 0 ? 0 : n - 1;
                var nz = e == 0 ? Vector3.back : Vector3.forward;
                if (rings[j].y < 1e-4f) continue;
                if (n > 1 && rings[n - 1].x < rings[0].x) nz = -nz;
                int ci = mb.Vert(new Vector3(0, 0, rings[j].x), nz, new Vector2(0.5f, 0.5f), c), r0 = mb.V.Count;
                for (int i = 0; i < seg; i++) mb.Vert(P[j, i], nz, Vector2.zero, c);
                for (int i = 0; i < seg; i++)
                {
                    int a = r0 + i, b = r0 + (i + 1) % seg;
                    if (Vector3.Dot(Vector3.Cross(mb.V[a] - mb.V[ci], mb.V[b] - mb.V[ci]), mb.N[ci]) > 0) mb.Tri(ci, a, b);
                    else mb.Tri(ci, b, a);
                }
            }
        }

        /// <summary>A block with rounded front and back edges from z0 to z1 (z0 &lt; z1), pinched by `waist` in the middle.</summary>
        public static void Soft(MB mb, float hw, float hh, float z0, float z1, float edge, Color32 c, float waist = 0f, float pow = 4f,
            int seg = 28, float wave = 0f, int waves = 10)
        {
            var r = new List<Vector3>();
            float len = z1 - z0;
            edge = Mathf.Min(edge, len * 0.48f);
            for (int i = 0; i <= 3; i++)
            {
                float a = i / 3f * Mathf.PI * 0.5f;
                float q = edge * (1f - Mathf.Sin(a));
                r.Add(new Vector3(z0 + edge * (1f - Mathf.Cos(a)), hw - q, hh - q));
            }
            if (waist > 0f)
                for (int i = 1; i <= 5; i++)
                {
                    float t = i / 6f;
                    float q = waist * Mathf.Sin(t * Mathf.PI);
                    r.Add(new Vector3(Mathf.Lerp(z0 + edge, z1 - edge, t), hw - q, hh - q));
                }
            for (int i = 3; i >= 0; i--)
            {
                float a = i / 3f * Mathf.PI * 0.5f;
                float q = edge * (1f - Mathf.Sin(a));
                r.Add(new Vector3(z1 - edge * (1f - Mathf.Cos(a)), hw - q, hh - q));
            }
            Loft(mb, r, c, pow, seg, wave, waves);
        }

        /// <summary>A rubber grip up +y from y0: soft bulges for the fingers, a coloured collar at each end, a round cap with a
        /// hanging loop on the far end.</summary>
        public static void Handle(MB mb, float y0, float len, float r, Color32 accent, bool loop = true)
        {
            int ribs = Mathf.Max(2, Mathf.RoundToInt(len / 0.05f));
            var p = new List<Vector2> { new Vector2(r * 0.9f, y0) };
            for (int i = 0; i < ribs; i++)
            {
                float a = y0 + len * (i + 0.5f) / ribs, b = y0 + len * (i + 1f) / ribs;
                p.Add(new Vector2(r * 1.1f, a));
                p.Add(new Vector2(r * 0.94f, b));
            }
            mb.Lathe(p, 14, Rubber);
            mb.Cylinder(new Vector3(0, y0 - 0.008f, 0), 0.016f, r * 1.0f, r * 1.16f, 14, accent);
            mb.Cylinder(new Vector3(0, y0 + len - 0.004f, 0), 0.014f, r * 1.18f, r * 1.12f, 14, accent);
            mb.Sphere(new Vector3(0, y0 + len + 0.01f, 0), new Vector3(r * 1.08f, r * 0.8f, r * 1.08f), accent, 6, 14);
            if (loop)
            {
                mb.Push(new Vector3(0, y0 + len + 0.01f + r * 1.25f, 0), Quaternion.Euler(90, 0, 0));
                mb.Torus(Vector3.zero, r * 0.72f, r * 0.24f, 14, 6, accent);
                mb.Pop();
            }
        }

        /// <summary>A round rod up +y with one painted band.</summary>
        public static void Rod(MB mb, float y0, float len, float r, Color32 c, Color32 band)
        {
            mb.Cylinder(new Vector3(0, y0, 0), len, r, r, 12, c, false);
            mb.Cylinder(new Vector3(0, y0 + len * 0.5f, 0), 0.03f, r * 1.14f, r * 1.14f, 12, band);
        }

        /// <summary>A clear tube up +y with two highlights running down it.</summary>
        public static void ClearTube(MB clear, float y0, float len, float r, Color32 tint, byte alpha = 60)
        {
            clear.Cylinder(new Vector3(0, y0, 0), len, r, r, 22, A(tint, alpha), false);
            foreach (var (a, w, k) in new[] { (35f, 0.3f, (byte)150), (75f, 0.1f, (byte)110), (215f, 0.3f, (byte)110) })
            {
                float a0 = a * Mathf.Deg2Rad, a1 = a0 + w;
                const int n = 4;
                var p = new List<Vector3>();
                var q = new List<Vector3>();
                var cp = new List<Color32>();
                var cq = new List<Color32>();
                float m = Mathf.Min(0.02f, len * 0.1f);
                for (int i = 0; i <= n; i++)
                {
                    float y = Mathf.Lerp(y0 + m, y0 + len - m, i / (float)n);
                    p.Add(new Vector3(Mathf.Cos(a0) * r * 1.01f, y, Mathf.Sin(a0) * r * 1.01f));
                    q.Add(new Vector3(Mathf.Cos(a1) * r * 1.01f, y, Mathf.Sin(a1) * r * 1.01f));
                    cp.Add(new Color32(255, 255, 255, k));
                    cq.Add(new Color32(255, 255, 255, k));
                }
                clear.Strip(p, q, cp, cq);
            }
        }

        /// <summary>Scatters round pores over the four long sides of a <see cref="Soft"/> block (hw, hh, waist, pow as given there,
        /// za..zb = the part between its rounded edges): pressed-in dots, darker than the foam, big ones and many small ones.</summary>
        public static void Pores(MB mb, float hw, float hh, float za, float zb, float waist, float pow, Color32 c, int seed, int n = 36)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var put = new List<Vector4>();
            for (int tries = 0; tries < n * 12 && put.Count < n; tries++)
            {
                int side = put.Count % 4;
                float r = put.Count % 5 == 0 ? R(0.006f, 0.008f) : R(0.0022f, 0.0045f), t = R(0.04f, 0.96f), z = Mathf.Lerp(za, zb, t),
                    q = waist * Mathf.Sin(t * Mathf.PI);
                float a = side < 2 ? hw - q : hh - q, b = side < 2 ? hh - q : hw - q, u = R(-0.74f, 0.74f), s = (side & 1) == 0 ? 1f : -1f;
                float lift = b * Mathf.Pow(1f - Mathf.Pow(Mathf.Abs(u), pow), 1f / pow);
                bool near = false;
                foreach (var p in put) if ((int)p.w == side && (new Vector2(p.x, p.y) - new Vector2(u * a, z)).magnitude < p.z + r + 0.003f)
                {
                    near = true;
                    break;
                }
                if (near) continue;
                put.Add(new Vector4(u * a, z, r, side));
                var at = side < 2 ? new Vector3(u * a, s * lift, z) : new Vector3(s * lift, u * a, z);
                mb.Sphere(at, side < 2 ? new Vector3(r, 0.0014f, r * 0.9f) : new Vector3(0.0014f, r, r * 0.9f), c, 4, 10);
            }
        }
    }
}

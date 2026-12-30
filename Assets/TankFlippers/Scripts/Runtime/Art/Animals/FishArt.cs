using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>
    /// Procedural fish generator. Builds a unit-length fish (head +Z, tail -Z) with two sub-meshes:
    /// 0 = textured body, 1 = vertex coloured parts (fins, eyes, accessories; rendered double sided).
    /// </summary>
    public static partial class FishArt
    {
        public class FishVisual
        {
            public Mesh mesh;
            public Material body;
            public Material parts;
            public float swimAmp, swimFreq, flap;
            /// <summary>How far it bends into a turn (parts of its length).</summary>
            public float bend;
            public Material[] Mats => mesh != null && mesh.subMeshCount < 2 ? new[] { body } : new[] { body, parts };
        }

        static readonly Dictionary<int, FishVisual> cache = new Dictionary<int, FishVisual>();

        public static FishVisual Get(FishSpecies s)
        {
            if (cache.TryGetValue(s.id, out var v)) return v;
            double began = LoadProf.Clock;
            v = s.morph != Morph.None ? MorphArt.Dress(Get(s.Root), s)
                : s.critter != null ? new FishVisual { mesh = CritterArt.Still(s.critter), body = CritterArt.Mat(s.critter),
                parts = CritterArt.Mat(s.critter) }
                : s.blend != null ? Modelled(s)
                : Build(s);
            cache[s.id] = v;
            LoadProf.fishMs += LoadProf.Clock - began;
            return v;
        }

        /// <summary>A fish from Blender: the shader bends it like the others (a shrimp only paddles).</summary>
        static FishVisual Modelled(FishSpecies s)
        {
            var t = BlendArt.Tex(string.IsNullOrEmpty(s.skin) ? s.blend : s.blend + "_" + s.skin);
            if (t == null) t = BlendArt.Tex(s.blend);
            var m = Mats.Toon(Color.white, t, false, 0.18f, 0.3f, "poolfish");
            bool shrimp = s.blend == "CherryShrimp";
            return new FishVisual { mesh = BlendArt.Mesh(s.blend), body = m, parts = m, swimAmp = shrimp ? 0.012f
                : s.blend == "SilverMono" || s.blend == "MarbledHatchetfish" ? 0.035f
                : s.blend == "TaxiBoxfish" ? 0.014f // (a car doesn't bend; the snorkel bass bends less than it thinks)
                : s.blend == "SnorkelBass" ? 0.03f
                : 0.05f, swimFreq = 5.5f, flap = 0f, bend = shrimp || s.blend == "TaxiBoxfish" ? 0f : 0.3f };
        }

        // ------------------------------------------------------------------ body model
        class BodyModel
        {
            public FishSpecies s;
            public float H, W, peak, nose, ped, eTop, eBot, bellyScale, bend;
            public bool ray;

            public float Prof(float t)
            {
                if (ray)
                {
                    float p = 1f - Mathf.Abs(t - 0.52f) / 0.48f;
                    return Mathf.Clamp01(p) * 0.9f + 0.1f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                }
                t = Mathf.Clamp01(t);
                if (t < peak)
                {
                    float u = t / peak;
                    float r = Mathf.Sin(u * Mathf.PI * 0.5f);
                    return ped + (1 - ped) * Mathf.Pow(r, 0.85f);
                }
                else
                {
                    float u = (t - peak) / (1 - peak);
                    float ex = 1.5f + nose * 3f;
                    return Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(u, ex)), 0.45f + (1 - nose) * 0.65f);
                }
            }

            public float WProf(float t)
            {
                if (ray) return Prof(t);
                // width tapers a bit faster at the tail
                float p = Prof(t);
                return Mathf.Lerp(p * p, p, 0.65f);
            }

            public float HProf(float t)
            {
                if (ray)
                {
                    float p = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI)); // sin(PI) is a hair below 0: Pow would be NaN
                    return Mathf.Pow(p, 0.6f);
                }
                return Prof(t);
            }

            public float Yc(float t) => bend * Mathf.Pow((t - 0.5f) * 2f, 2f) * 0.22f;

            public Vector3 S(float t, float th)
            {
                float st = Mathf.Sin(th), ct = Mathf.Cos(th);
                float e = ct >= 0 ? eTop : eBot;
                float sx = Mathf.Sign(st) * Mathf.Pow(Mathf.Abs(st), 2f / e);
                float sy = Mathf.Sign(ct) * Mathf.Pow(Mathf.Abs(ct), 2f / e);
                if (sy < 0) sy *= bellyScale;
                float w = W * WProf(t);
                float h = H * HProf(t);
                return new Vector3(w * sx, Yc(t) + h * sy, t - 0.5f);
            }

            public Vector3 Nrm(float t, float th)
            {
                const float ep = 0.01f;
                Vector3 tt = S(Mathf.Min(1, t + ep), th) - S(Mathf.Max(0, t - ep), th);
                Vector3 tth = S(t, th + ep) - S(t, th - ep);
                Vector3 n = Vector3.Cross(tt, tth);
                if (n.sqrMagnitude < 1e-12f) return t > 0.5f ? Vector3.forward : Vector3.back;
                return n.normalized;
            }

            /// <summary>Half height of body at t (for sizing features).</summary>
            public float Hh(float t) => H * HProf(t);
        }

        static BodyModel MakeModel(FishSpecies s)
        {
            var m = new BodyModel { s = s };
            m.H = s.height * 0.5f;
            m.W = s.width * 0.5f;
            m.peak = Mathf.Clamp(s.peak, 0.25f, 0.8f);
            m.nose = s.nose;
            m.ped = 0.2f;
            m.eTop = 2f;
            m.eBot = 2f;
            m.bellyScale = s.behave == Behave.Bottom ? 0.75f : 1f;
            switch (s.body)
            {
                case Body.Eel: m.ped = 0.45f; m.peak = 0.6f; break;
                case Body.Ray:
                    m.ray = true;
                    m.H = s.height * 0.5f;
                    m.W = s.width * 0.5f;
                    break;
                case Body.Round: m.ped = 0.18f; break;
                case Body.Box:
                    m.eTop = 7f;
                    m.eBot = 7f;
                    m.ped = 0.3f;
                    m.nose = 1f;
                    m.peak = 0.5f;
                    break;
                case Body.Blob: m.ped = 0.25f; m.bellyScale = 1.15f; break;
                case Body.Shark: m.ped = 0.12f; break;
                case Body.Disc: m.ped = 0.14f; break;
                case Body.Bread:
                    m.eTop = 2.3f;
                    m.eBot = 9f;
                    m.ped = 0.55f;
                    m.peak = 0.5f;
                    m.nose = 1f;
                    break;
                case Body.Axolotl: m.ped = 0.35f; m.eBot = 3f; break;
                case Body.Banana:
                    m.ped = 0.35f;
                    m.peak = 0.5f;
                    m.nose = 0.3f;
                    m.bend = 1f;
                    break;
            }
            return m;
        }

        // ------------------------------------------------------------------ build
        static FishVisual Build(FishSpecies s)
        {
            var mb = new MB();
            var bm = MakeModel(s);
            var rng = new System.Random(s.id * 7919 + 13);

            mb.Sub(0);
            if (s.body == Body.Seahorse) BuildSeahorse(mb, s);
            else if (s.body == Body.Rock) BuildRock(mb);
            else BuildBody(mb, bm);

            mb.Sub(1);
            if (s.body != Body.Seahorse && s.body != Body.Rock)
            {
                BuildTail(mb, s, bm);
                BuildDorsal(mb, s, bm);
                BuildSideFins(mb, s, bm);
                BuildFace(mb, s, bm);
                BuildFeatures(mb, s, bm, rng);
            }
            else if (s.body == Body.Rock)
            {
                Vector3 eyeL = new Vector3(-0.17f, 0.18f, 0.32f), eyeR = new Vector3(0.17f, 0.18f, 0.32f);
                Eye(mb, eyeL, new Vector3(-0.4f, 0.3f, 0.8f).normalized, 0.11f * s.eyeSize, true, s);
                Eye(mb, eyeR, new Vector3(0.4f, 0.3f, 0.8f).normalized, 0.11f * s.eyeSize, true, s);
                if (s.Has(Feat.Sunglasses)) BuildRockStar(mb);
            }

            var vis = new FishVisual();
            vis.mesh = mb.ToMesh("fish_" + s.name);
            var tex = BodyTexture(s);
            vis.body = Mats.Toon(Color.white, tex, false, 0.35f, 0.12f, "fish" + s.id);
            vis.parts = Mats.VertexCullOff;
            vis.swimAmp = s.body == Body.Eel ? 0.09f
                : s.body == Body.Ray ? 0.015f
                : s.body == Body.Round || s.body == Body.Box ? 0.03f
                : s.body == Body.Rock ? 0f
                : s.body == Body.Seahorse ? 0.015f
                : 0.055f;
            vis.swimFreq = s.body == Body.Eel ? 11f : 5.5f;
            vis.flap = s.body == Body.Ray ? 0.12f : 0f;
            vis.bend = s.body == Body.Eel ? 0.55f
                : s.body == Body.Fish || s.body == Body.Shark || s.body == Body.Axolotl ? 0.34f
                : s.body == Body.Disc || s.body == Body.Blob || s.body == Body.Banana ? 0.16f
                : 0f;
            return vis;
        }

        static void BuildBody(MB mb, BodyModel bm)
        {
            int rings = bm.s.body == Body.Eel ? 44 : 26;
            int seg = 20;
            int start = mb.VertCount;
            for (int j = 0; j <= rings; j++)
            {
                float t = (float)j / rings;
                // pack more rings near the nose for a nicer head
                t = 1f - Mathf.Pow(1f - t, 1.15f);
                for (int i = 0; i <= seg; i++)
                {
                    float th = (float)i / seg * Mathf.PI * 2f;
                    Vector3 p = bm.S(t, th);
                    Vector3 n = j == rings ? Vector3.forward : bm.Nrm(t, th);
                    mb.Vert(p, n, new Vector2(t, (float)i / seg), new Color32(255, 255, 255, 255));
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = start + j * (seg + 1) + i;
                    int b = a + 1;
                    int d = a + seg + 1;
                    int c = d + 1;
                    mb.Quad(a, d, c, b);
                }
            // tail cap
            int ci = mb.Vert(new Vector3(0, bm.Yc(0), -0.5f), Vector3.back, new Vector2(0, 0.5f), new Color32(255, 255, 255, 255));
            for (int i = 0; i < seg; i++) mb.Tri(ci, start + i, start + i + 1);
        }

        static void BuildRock(MB mb)
        {
            int lat = 12, lon = 18;
            int start = mb.VertCount;
            for (int y = 0; y <= lat; y++)
                for (int x = 0; x <= lon; x++)
                {
                    float th = (float)y / lat * Mathf.PI, ph = (float)x / lon * Mathf.PI * 2;
                    Vector3 d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    float n = 1f + 0.12f * (Tex.ValueNoise(d.x * 3 + 5, d.y * 3 + d.z * 2, 3) - 0.5f) * 2f;
                    Vector3 p = new Vector3(d.x * 0.35f, d.y * 0.24f, d.z * 0.45f) * n;
                    if (p.y < -0.12f) p.y = -0.12f - (p.y + 0.12f) * 0.2f;
                    mb.Vert(p, d, new Vector2((float)x / lon, (float)y / lat), new Color32(255, 255, 255, 255));
                }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * (lon + 1) + x, b = a + lon + 1;
                    mb.Quad(a, a + 1, b + 1, b);
                }
        }

        /// <summary>What turns a rock into a rock star: shades, a mohawk and a gold chain.</summary>
        static void BuildRockStar(MB mb)
        {
            Color32 black = new Color32(18, 16, 26, 255), gold = new Color32(255, 200, 60, 255);
            foreach (float x in new[] { -0.17f, 0.17f })
            {
                mb.Push(new Vector3(x * 1.12f, 0.2f, 0.43f), Quaternion.Euler(-12, x * 130f, 0));
                mb.RoundBox(Vector3.zero, new Vector3(0.24f, 0.15f, 0.035f), 0.017f, black, 3);
                mb.RoundBox(new Vector3(-0.05f, 0.025f, 0.014f), new Vector3(0.07f, 0.03f, 0.012f), 0.005f, new Color32(150, 140, 190, 255), 2);
                mb.Pop();
            }
            mb.RoundBox(new Vector3(0, 0.225f, 0.46f), new Vector3(0.12f, 0.03f, 0.03f), 0.012f, black, 2);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f, z = Mathf.Lerp(0.26f, -0.32f, t), y = 0.2f - 0.1f * t * t;
                mb.Push(new Vector3(0, y, z), Quaternion.Euler(-34f * t - 6f, 0, 0), new Vector3(0.35f, 1f, 1f));
                mb.Cone(Vector3.zero, 0.24f - 0.05f * Mathf.Abs(t - 0.4f), 0.085f, 8, i % 2 == 0 ? new Color32(255, 58, 138, 255) : new Color32(255, 120, 190, 255));
                mb.Pop();
            }
            var chain = new List<Vector3>();
            var r = new List<float>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / 12f);
                chain.Add(new Vector3(Mathf.Sin(a) * 0.36f, -0.02f - 0.07f * Mathf.Cos(a), Mathf.Cos(a) * 0.46f));
                r.Add(0.016f);
            }
            mb.Tube(chain, r, 6, gold);
            mb.Sphere(new Vector3(0, -0.12f, 0.47f), new Vector3(0.05f, 0.05f, 0.02f), 8, 12, gold);
        }

        static void BuildSeahorse(MB mb, FishSpecies s)
        {
            // S-shaped body along a path in the YZ plane, head on top facing +Z
            var path = new List<Vector3>();
            var rad = new List<float>();
            int n = 26;
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n; // 0 = tail tip, 1 = neck
                float y = Mathf.Lerp(-0.55f, 0.32f, t);
                float z = -0.18f * Mathf.Sin(t * Mathf.PI * 1.2f)
                    + (t < 0.25f ? 0.25f * Mathf.Pow(1 - t / 0.25f, 2) * Mathf.Sin((1 - t / 0.25f) * 4f) : 0);
                path.Add(new Vector3(0, y, z));
                float r = t < 0.3f ? Mathf.Lerp(0.015f, 0.06f, t / 0.3f)
                    : Mathf.Lerp(0.06f, 0.13f, Mathf.Sin((t - 0.3f) / 0.7f * Mathf.PI * 0.85f));
                if (t > 0.9f) r *= Mathf.Lerp(1f, 0.7f, (t - 0.9f) / 0.1f);
                rad.Add(r);
            }
            mb.Tube(path, rad, 14, new Color32(255, 255, 255, 255));
            // head
            mb.Sub(0);
            Vector3 head = new Vector3(0, 0.4f, 0.02f);
            mb.Sphere(head, new Vector3(0.09f, 0.1f, 0.11f), 10, 14, new Color32(255, 255, 255, 255));
            mb.Sub(1);
            Color32 bc = s.c1, dc = s.c3;
            // snout
            var sp = new List<Vector3> { head + new Vector3(0, 0, 0.05f), head + new Vector3(0, -0.02f, 0.14f),
                head + new Vector3(0, -0.04f, 0.24f) };
            mb.Tube(sp, new List<float> { 0.045f, 0.03f, 0.03f }, 10, bc);
            // crown
            for (int i = 0; i < 4; i++) mb.Cone(head + new Vector3(0, 0.08f, -0.02f - i * 0.025f), 0.05f, 0.018f, 6, dc);
            Eye(mb, head + new Vector3(-0.07f, 0.02f, 0.05f), new Vector3(-1, 0.2f, 0.4f).normalized, 0.035f, false, s);
            Eye(mb, head + new Vector3(0.07f, 0.02f, 0.05f), new Vector3(1, 0.2f, 0.4f).normalized, 0.035f, false, s);
            // dorsal fin on the back
            var outl = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float a = (float)i / 8;
                outl.Add(new Vector3(0, Mathf.Lerp(-0.15f, 0.12f, a), -0.15f - Mathf.Sin(a * Mathf.PI) * 0.11f));
            }
            mb.FlatFan(outl, new Vector3(0, -0.02f, -0.12f), s.fin, Mats.Shade((Color32)s.fin, 1.25f), Vector3.right);
            // ridges
            for (int i = 4; i < n - 2; i += 3)
            {
                Vector3 p = path[i];
                mb.Torus(p, rad[i] * 0.95f, 0.008f, 10, 4, Mats.Shade((Color32)s.c1, 0.8f));
            }
            if (s.Has(Feat.Horn))
            {
                // a sea unicorn: the horn, and a mane in all colours
                mb.Push(head + new Vector3(0, 0.07f, 0.07f), Quaternion.Euler(38, 0, 0));
                for (int i = 0; i < 6; i++)
                    mb.Cylinder(new Vector3(0, i * 0.035f, 0), 0.036f, 0.034f - i * 0.0052f, 0.03f - i * 0.0052f, 10,
                        i % 2 == 0 ? new Color32(255, 214, 90, 255) : new Color32(255, 246, 214, 255), true);
                mb.Pop();
                Color32[] mane = { Mats.C32("ff5a8a"), Mats.C32("ffb03a"), Mats.C32("ffe85a"), Mats.C32("5ae07a"), Mats.C32("4ab8ff"), Mats.C32("a878ff") };
                for (int i = 0; i < 9; i++)
                {
                    var p = i < 3 ? head + new Vector3(0, 0.09f - i * 0.045f, -0.06f - i * 0.02f) : path[n - (i - 3) * 2];
                    float back = i < 3 ? 0f : rad[n - (i - 3) * 2] * 0.8f;
                    for (int k = -1; k <= 1; k++)
                        Leaf(mb, p + new Vector3(k * 0.02f, 0, -back), new Vector3(k * 0.35f, 0.25f, -1f).normalized, 0.17f - i * 0.008f, 0.045f, mane[(i + k + 6) % 6]);
                }
            }
            if (s.Has(Feat.Leaves))
            {
                var leafC = (Color32)s.c2;
                for (int i = 3; i < n; i += 3)
                {
                    Vector3 p = path[i];
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 dir = new Vector3(k * 0.8f, 0.2f, -0.6f).normalized;
                        Leaf(mb, p + dir * rad[i], dir, 0.14f, 0.06f, leafC);
                    }
                }
                Leaf(mb, head + new Vector3(0, 0.08f, 0), new Vector3(0, 1, -0.4f).normalized, 0.12f, 0.05f, leafC);
            }
        }

        static void Leaf(MB mb, Vector3 basePos, Vector3 dir, float len, float wid, Color32 c)
        {
            Vector3 side = Vector3.Cross(dir, Vector3.forward);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            var outl = new List<Vector3>();
            for (int i = 0; i <= 8; i++)
            {
                float a = (float)i / 8 * Mathf.PI * 2;
                float along = (Mathf.Cos(a) * 0.5f + 0.5f) * len;
                float w = Mathf.Sin(a) * wid * Mathf.Sin((along / len) * Mathf.PI);
                outl.Add(basePos + dir * along + side * w);
            }
            mb.FlatFan(outl, basePos + dir * len * 0.5f, c, Mats.Shade(c, 0.8f), Vector3.Cross(dir, side));
        }
    }
}

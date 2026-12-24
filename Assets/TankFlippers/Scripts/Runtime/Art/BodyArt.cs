using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public class CharLook
    {
        public Color skin = Mats.Hex("f0c8a0"), shirt = Mats.Hex("3a8ad8"), pants = Mats.Hex("3a4a6a"), hair = Mats.Hex("6a4020"),
            shoes = Mats.Hex("3a3030"), accent = Mats.Hex("ff8a2a");
        public Color eye = Mats.Hex("6a4a2a");  // iris
        public int hair_ = 1;       // 0 bald, 1 short, 2 long, 3 mohawk, 4 bun, 5 curly
        public int hat;             // 0 none, 1 beanie, 2 captain, 3 chef, 4 top hat, 5 bowl (robot), 6 cap, 7 tiara
        public int extra;           // 0 none, 1 beard, 2 goggles, 3 glasses, 4 apron, 5 labcoat, 6 pearls, 7 ghost
        public float height = 1.0f, width = 1.0f, belly = 0f;
        public float jaw = 1f;      // 0.85 soft/narrow .. 1.15 square
        public float nose = 1f;     // nose size
        public bool robot;
        public int top = -1;        // clothing: -1 auto, 0 t-shirt (short sleeves), 1 button shirt, 2 sweater, 3 wetsuit (zip)
        public int hero = -1;       // playable character (HeroArt), -1 = everybody else
        public Color? hand, fore;   // glove / hand colour and first-person forearm, when they aren't bare skin
        public Color32 HandC => (Color32)(hand ?? (robot ? Mats.Hex("8a98a8") : skin));
        public Color32 ForeC => (Color32)(fore ?? (robot ? Mats.Hex("8a98a8") : skin));
    }

    /// <summary>Character heads and hands: sculpted from deformed spheres so they read as human faces
    /// (skull + jaw, cheekbones, eye sockets, a real nose, shaped ears, lids, brows, lips) while staying
    /// chunky and cartoony. Pure mesh code (MB only), so it can be previewed outside Unity.</summary>
    public static class BodyArt
    {
        // head-local space: origin at the top of the neck, +z = face, +y = up. Eyes sit at y = EyeY.
        public const float EyeY = 0.15f, EyeX = 0.059f;
        static readonly Vector3 SkullC = new Vector3(0, 0.155f, -0.012f);

        /// <summary>Head shape: maps a unit direction from the skull centre to a surface offset.</summary>
        static Vector3 HeadShape(Vector3 d, float jaw)
        {
            float x = d.x * 0.163f, y = d.y * 0.178f, z = d.z * 0.172f;
            float low = Mathf.Clamp01(-d.y);            // lower half of the head
            float front = Mathf.Clamp01(d.z);
            // jaw: narrower and pulled forward towards the chin, a little squarer for "jaw > 1"
            float taper = Mathf.Lerp(1f, 0.8f + 0.25f * (jaw - 1f), Mathf.SmoothStep(0, 1, low));
            x *= taper;
            z = z * Mathf.Lerp(1f, 0.9f, low) + low * low * front * 0.03f;
            y *= Mathf.Lerp(1f, 1.06f, low); // a bit of length to the lower face
            // chin: a soft rounded bump at the bottom front
            float chin = Mathf.Clamp01(1f - new Vector2(d.x * 1.8f, (d.y + 0.8f) * 2.2f).magnitude) * front;
            z += chin * 0.012f;
            // cheekbones: a touch wider just under the eyes
            float cheek =
                Mathf.Clamp01(1f - Mathf.Abs(d.y + 0.18f) * 4.5f) * Mathf.Clamp01(Mathf.Abs(d.x) * 1.6f) * Mathf.Clamp01(d.z * 1.6f + 0.3f);
            x += Mathf.Sign(d.x) * cheek * 0.012f;
            // flatter face plane and a slightly flatter back of the head
            if (d.z > 0) z -= Mathf.Clamp01(d.z - 0.55f) * 0.022f;
            else z *= 0.96f;
            // eye sockets: shallow dents where the eyes sit
            for (int s = -1; s <= 1; s += 2)
            {
                var e = new Vector2(d.x - s * 0.36f, d.y + 0.03f);
                float dent = Mathf.Clamp01(1f - e.magnitude * 4.2f) * front;
                z -= dent * 0.012f;
            }
            // brow ridge
            float brow = Mathf.Clamp01(1f - Mathf.Abs(d.y - 0.2f) * 7f) * Mathf.Clamp01(1f - Mathf.Abs(d.x) * 1.6f) * front;
            z += brow * 0.006f;
            return new Vector3(x, y, z);
        }

        static Color32 Mix(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), a.a);
        }

        /// <summary>Smooth sphere-topology mesh from a shape function (unit dir -> local offset) with
        /// normals from the surface derivatives. thetaMax(phi) limits the cap (hair), 180 = full sphere.</summary>
        public static Vector3[,] Blob(MB mb, Vector3 center, System.Func<Vector3, Vector3> shape, int lat, int lon,
            System.Func<Vector3, Vector3, Color32> color, System.Func<float, float> thetaMax = null, bool mirrored = false)
        {
            var P = new Vector3[lat + 1, lon + 1];
            var D = new Vector3[lat + 1, lon + 1];
            for (int y = 0; y <= lat; y++)
                for (int x = 0; x <= lon; x++)
                {
                    float ph = (float)x / lon * Mathf.PI * 2f;
                    float tmax = thetaMax != null ? thetaMax(ph) : Mathf.PI;
                    float th = (float)y / lat * tmax;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Cos(ph));
                    D[y, x] = d;
                    P[y, x] = shape(d);
                }
            int start = mb.VertCount;
            for (int y = 0; y <= lat; y++)
                for (int x = 0; x <= lon; x++)
                {
                    int xp = x == lon ? 1 : x + 1, xm = x == 0 ? lon - 1 : x - 1;
                    Vector3 du = P[y, xp] - P[y, xm];
                    Vector3 dv = P[Mathf.Min(lat, y + 1), x] - P[Mathf.Max(0, y - 1), x];
                    Vector3 n = Vector3.Cross(dv, du);
                    if (n.sqrMagnitude < 1e-12f || y == 0 || (y == lat && thetaMax == null)) n = P[y, x];
                    if (Vector3.Dot(n, P[y, x]) < 0) n = -n;
                    mb.Vert(center + P[y, x], n.normalized, new Vector2((float)x / lon, (float)y / lat), color(D[y, x], P[y, x]));
                }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = start + y * (lon + 1) + x, b = a + lon + 1;
                    if (mirrored) mb.Quad(a, a + 1, b + 1, b); else mb.Quad(a, b, b + 1, a + 1);
                }
            return P;
        }

        /// <summary>Z of the face surface at head-local (x, y), found by casting along -z into the skull grid.</summary>
        static float FaceZ(Vector3[,] P, float x, float y)
        {
            int lat = P.GetLength(0) - 1, lon = P.GetLength(1) - 1;
            float best = -1f;
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    var a = P[j, i] + SkullC;
                    var b = P[j, i + 1] + SkullC;
                    var c = P[j + 1, i + 1] + SkullC;
                    var d = P[j + 1, i] + SkullC;
                    if (a.z + b.z + c.z + d.z < 0) continue;
                    best = Mathf.Max(best, TriZ(a, b, c, x, y), TriZ(a, c, d, x, y));
                }
            return best;
        }

        static float TriZ(Vector3 a, Vector3 b, Vector3 c, float x, float y)
        {
            float den = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
            if (Mathf.Abs(den) < 1e-10f) return -1f;
            float w1 = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (y - c.y)) / den;
            float w2 = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (y - c.y)) / den;
            float w3 = 1 - w1 - w2;
            if (w1 < -0.001f || w2 < -0.001f || w3 < -0.001f) return -1f;
            return w1 * a.z + w2 * b.z + w3 * c.z;
        }

        /// <summary>Everything on a human head except the eyeballs (those blink, see <see cref="Eyes"/>).
        /// face = false leaves out mouth and brows so they can be built per expression with <see cref="FaceParts"/>
        /// (pass it the returned skull grid).</summary>
        public static Vector3[,] Head(MB hb, CharLook l, bool face = true)
        {
            Color32 skin = (Color32)l.skin, hair = (Color32)l.hair, acc = (Color32)l.accent;
            Color32 blush = Mix(skin, new Color32(240, 120, 120, 255), 0.22f);
            Color32 shadow = Mats.Shade(skin, 0.86f);
            float jaw = l.jaw;
            // ---- skull + face in one smooth piece, with a hint of blush on the cheeks
            var P = Blob(hb, SkullC, d => HeadShape(d, jaw), 22, 30, (d, p) =>
            {
                float ch = 0;
                for (int s = -1; s <= 1; s += 2)
                    ch = Mathf.Max(ch,
                        Mathf.Clamp01(1f - new Vector2(d.x - s * 0.52f, d.y + 0.32f).magnitude * 3.2f) * Mathf.Clamp01(d.z * 2f));
                return Mix(skin, blush, ch);
            });
            // ---- nose: bridge, rounded tip, nostril wings
            float ns = l.nose;
            float tipY = 0.088f, tipZ = FaceZ(P, 0, tipY);
            hb.Push(new Vector3(0, 0.112f, FaceZ(P, 0, 0.112f) - 0.012f), Quaternion.Euler(-18, 0, 0));
            hb.Sphere(Vector3.zero, new Vector3(0.017f, 0.034f, 0.02f) * ns, skin, 7, 10);
            hb.Pop();
            hb.Sphere(new Vector3(0, tipY, tipZ + 0.01f * ns), new Vector3(0.022f, 0.02f, 0.022f) * ns, skin, 7, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                hb.Sphere(new Vector3(s * 0.019f * ns, tipY - 0.006f, tipZ - 0.002f), new Vector3(0.013f, 0.012f, 0.014f) * ns, skin, 5, 8);
                hb.Sphere(new Vector3(s * 0.009f * ns, tipY - 0.017f * ns, tipZ + 0.006f), new Vector3(0.006f, 0.004f, 0.006f) * ns,
                    Mats.Shade(skin, 0.45f), 4, 6);
            }
            float my = 0.043f, mz = FaceZ(P, 0, my);
            if (face) FaceParts(hb, l, P, 0);
            // ---- ears: outer shell, rim and a darker bowl, set back on the sides and tilted
            for (int s = -1; s <= 1; s += 2)
            {
                hb.Push(new Vector3(s * 0.157f, 0.128f, -0.012f), Quaternion.Euler(-8, s * 18f, s * -6f));
                hb.Sphere(new Vector3(s * 0.012f, 0, 0), new Vector3(0.016f, 0.048f, 0.03f), skin, 6, 10);
                hb.Sphere(new Vector3(s * 0.02f, 0.004f, 0.002f), new Vector3(0.008f, 0.033f, 0.019f), shadow, 5, 8);
                hb.Sphere(new Vector3(s * 0.014f, -0.036f, 0.004f), new Vector3(0.012f, 0.016f, 0.014f), skin, 5, 7); // lobe
                hb.Pop();
            }
            Hair(hb, l, hair);
            // ---- extras
            if (l.extra == 1)
            {
                // beard: a shell hugging chin and jaw (a cap grown up from the chin), sideburns up to the ears,
                // plus a bushy moustache over the lip
                Blob(hb, SkullC, d =>
                {
                    var m = new Vector3(d.x, -d.y, d.z);
                    float bush = 1.06f + 0.08f * Mathf.Clamp01(d.y) * Mathf.Clamp01(d.z + 0.4f); // fuller at the chin
                    return HeadShape(m, jaw) * bush + new Vector3(0, -0.012f * Mathf.Clamp01(d.y), 0.008f);
                }, 12, 26, (d, p) => Mix(hair, Mats.Shade(hair, 0.84f), Mathf.Clamp01(d.y)), ph => BeardLine(ph), true);
                hb.Sphere(new Vector3(0, my + 0.015f, mz + 0.008f), new Vector3(0.048f, 0.013f, 0.017f), Mats.Shade(hair, 0.95f), 5, 10);
                for (int s = -1; s <= 1; s += 2)
                    hb.Sphere(new Vector3(s * 0.04f, my + 0.004f, mz + 0.001f), new Vector3(0.022f, 0.013f, 0.015f),
                        Mats.Shade(hair, 0.95f), 5, 8);
            }
            if (l.extra == 2)
            {
                // diving goggles pushed onto the forehead
                Color32 strap = (Color32)Mats.Hex("2a2a36"), lens = (Color32)Mats.Hex("80e0ff");
                hb.Push(SkullC + new Vector3(0, 0.072f, 0), Quaternion.Euler(-12, 0, 0));
                hb.Torus(Vector3.zero, 0.172f, 0.014f, 24, 5, strap);
                hb.Pop();
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * 0.055f, y = 0.236f, z = FaceZ(P, x, y);
                    hb.Push(new Vector3(x, y, z + 0.014f), Quaternion.Euler(70, 0, 0));
                    hb.Cylinder(new Vector3(0, -0.012f, 0), 0.03f, 0.036f, 0.036f, 14, strap);
                    hb.Cylinder(new Vector3(0, 0.012f, 0), 0.008f, 0.03f, 0.03f, 14, Mats.Glow(lens));
                    hb.Pop();
                }
            }
            if (l.extra == 3)
            {
                Color32 frame = (Color32)Mats.Hex("2a2a2a");
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * EyeX, z = FaceZ(P, x, EyeY) + 0.026f;
                    hb.Push(new Vector3(x, EyeY, z), Quaternion.Euler(90, 0, 0));
                    hb.Torus(Vector3.zero, 0.034f, 0.0055f, 16, 4, frame);
                    hb.Pop();
                    var arm = new List<Vector3> { new Vector3(s * (EyeX + 0.034f), EyeY + 0.004f, z - 0.002f),
                        new Vector3(s * 0.15f, EyeY + 0.006f, z - 0.06f), new Vector3(s * 0.163f, EyeY - 0.005f, -0.01f) };
                    hb.Tube(arm, new[] { 0.004f, 0.004f, 0.004f }, 4, frame);
                }
                hb.Tube(new List<Vector3> { new Vector3(-0.025f, EyeY + 0.006f, FaceZ(P, 0, EyeY) + 0.022f),
                    new Vector3(0, EyeY + 0.011f, FaceZ(P, 0, EyeY) + 0.026f),
                    new Vector3(0.025f, EyeY + 0.006f, FaceZ(P, 0, EyeY) + 0.022f) }, new[] { 0.004f, 0.004f, 0.004f }, 4, frame);
            }
            Hat(hb, l, acc);
            return P;
        }

        /// <summary>Expressions <see cref="FaceParts"/> can build (same order as the NPC Face enum).</summary>
        public const int ExprNeutral = 0, ExprShocked = 1, ExprAngry = 2, ExprLaugh = 3, ExprSputter = 4, ExprDizzy = 5, ExprCount = 6;
        /// <summary>Expressions that draw their own closed / squeezed / spiral eyes (the eyeballs are hidden).</summary>
        public static bool ExprHidesEyes(int e) => e == ExprLaugh || e == ExprSputter || e == ExprDizzy;

        /// <summary>Mouth, brows (and for some expressions eyes / puffed cheeks) on a head built with face = false.</summary>
        public static void FaceParts(MB hb, CharLook l, Vector3[,] P, int expr)
        {
            Color32 skin = (Color32)l.skin, hair = (Color32)l.hair;
            Color32 lip = Mix(Mats.Shade(skin, 0.9f), new Color32(200, 90, 90, 255), 0.35f);
            Color32 line = Mats.Shade(skin, 0.38f), dark = new Color32(70, 24, 32, 255), teeth = new Color32(248, 244, 236, 255);
            Color32 tongue = new Color32(222, 104, 116, 255), ink = new Color32(42, 28, 24, 255);
            Color32 browC = l.hair_ == 0 && l.extra != 1 ? Mats.Shade(skin, 0.55f) : Mats.Shade(hair, 0.85f);
            float my = 0.043f, mz = FaceZ(P, 0, my);
            Vector3 On(float x, float y, float off) => new Vector3(x, y, FaceZ(P, x, y) + off);
            // a curve on the face: f(u) for u in 0..1 gives (x, y)
            void Curve(System.Func<float, Vector2> f, int n, float r0, float r1, Color32 c, float off = 0.0015f)
            {
                var pts = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n;
                    var q = f(u);
                    pts.Add(On(q.x, q.y, off));
                    rad.Add(Mathf.Lerp(r0, r1, Mathf.Sin(u * Mathf.PI)));
                }
                hb.Tube(pts, rad, 5, c);
            }
            // an open mouth: dark fill (an outline fan) on the face, with a lip rim
            void Open(System.Func<float, Vector2> outline, int n, Color32 rim, float rimR)
            {
                var pts = new List<Vector3>();
                Vector3 cen = Vector3.zero;
                for (int i = 0; i <= n; i++)
                {
                    var q = outline(i / (float)n);
                    var v = On(q.x, q.y, 0.0012f);
                    pts.Add(v);
                    cen += v;
                }
                cen /= pts.Count;
                cen.z -= 0.004f;
                hb.FlatFan(pts, cen, Mats.Shade(dark, 0.6f), dark, Vector3.forward);
                var rr = new List<float>();
                var rp = new List<Vector3>();
                foreach (var v in pts) { rp.Add(v + new Vector3(0, 0, 0.0008f)); rr.Add(rimR); }
                hb.Tube(rp, rr, 5, rim, false);
            }
            Vector2 Ell(float u, float cx, float cy, float rx, float ry) =>
                new Vector2(cx + Mathf.Cos(u * Mathf.PI * 2) * rx, cy + Mathf.Sin(u * Mathf.PI * 2) * ry);

            // ---- mouth
            switch (expr)
            {
                default: // neutral: soft smile line, upper/lower lip
                    {
                        var ln = new List<Vector3>();
                        var rad = new List<float>();
                        for (int i = 0; i <= 8; i++)
                        {
                            float u = i / 8f * 2f - 1f, x = u * 0.034f;
                            ln.Add(new Vector3(x, my + u * u * 0.007f, FaceZ(P, x, my + u * u * 0.007f) - 0.0005f));
                            rad.Add(0.0042f * (1f - u * u * 0.45f));
                        }
                        hb.Tube(ln, rad, 6, line);
                        hb.Sphere(new Vector3(0, my - 0.012f, mz - 0.004f), new Vector3(0.024f, 0.009f, 0.011f), lip, 5, 10);
                        hb.Sphere(new Vector3(0, my + 0.007f, mz - 0.003f), new Vector3(0.022f, 0.005f, 0.008f), Mix(lip, skin, 0.4f), 4,
                            10);
                        break;
                    }
                case ExprShocked: // a round "O"
                    Open(u => Ell(u, 0, my - 0.006f, 0.017f, 0.024f), 18, lip, 0.0052f);
                    hb.Sphere(On(0, my - 0.022f, -0.0005f), new Vector3(0.011f, 0.005f, 0.004f), tongue, 4, 8);
                    break;
                case ExprAngry: // gritted teeth in a flat, down-turned mouth
                    Open(u => Ell(u, 0, my - 0.004f, 0.029f, 0.0105f), 20, Mats.Shade(lip, 0.85f), 0.0042f);
                    hb.Sphere(On(0, my - 0.004f, 0.0006f), new Vector3(0.026f, 0.0085f, 0.0035f), teeth, 4, 12);
                    Curve(u => new Vector2((u * 2 - 1) * 0.024f, my - 0.004f), 6, 0.0011f, 0.0013f, Mats.Shade(teeth, 0.6f), 0.0042f);
                    for (int k = -2; k <= 2; k++)
                        Curve(u => new Vector2(k * 0.0085f, my - 0.011f + u * 0.014f), 2, 0.0009f, 0.0011f, Mats.Shade(teeth, 0.65f),
                            0.0042f);
                    for (int k = -1; k <= 1; k += 2)
                        // corners pulled down
                        Curve(u => new Vector2(k * (0.03f + u * 0.008f), my - 0.004f - u * u * 0.011f), 4, 0.0026f, 0.003f, line, 0.001f);
                    break;
                case ExprLaugh: // big open "D" with upper teeth and a tongue
                    {
                        System.Func<float, Vector2> d = u =>
                        {
                            float a = u * Mathf.PI * 2;
                            float x = Mathf.Cos(a) * 0.036f, y = Mathf.Sin(a);
                            return new Vector2(x, my + 0.004f + (y > 0 ? y * 0.005f : y * 0.026f) + Mathf.Abs(Mathf.Cos(a)) * 0.004f);
                        };
                        Open(d, 24, lip, 0.0045f);
                        hb.Sphere(On(0, my + 0.0035f, 0.0004f), new Vector3(0.028f, 0.0055f, 0.004f), teeth, 4, 12);
                        hb.Sphere(On(0, my - 0.016f, -0.0006f), new Vector3(0.019f, 0.008f, 0.005f), tongue, 5, 10);
                        // happy cheeks
                        for (int k = -1; k <= 1; k += 2)
                            hb.Sphere(On(k * 0.062f, my + 0.032f, -0.006f), new Vector3(0.024f, 0.016f, 0.014f),
                                Mix(skin, new Color32(240, 110, 110, 255), 0.35f), 5, 8);
                        break;
                    }
                case ExprSputter: // puffed cheeks, small open mouth to one side (spitting water)
                    Open(u => Ell(u, 0.009f, my - 0.003f, 0.012f, 0.009f), 14, lip, 0.0045f);
                    for (int k = -1; k <= 1; k += 2)
                        hb.Sphere(On(k * 0.058f, my + 0.012f, -0.012f), new Vector3(0.032f, 0.027f, 0.024f),
                            Mix(skin, new Color32(240, 120, 120, 255), 0.2f), 6, 10);
                    break;
                case ExprDizzy: // wobbly line with the tongue poking out
                    Curve(u => new Vector2((u * 2 - 1) * 0.033f, my - 0.004f + Mathf.Sin(u * Mathf.PI * 3) * 0.0045f), 12, 0.0026f, 0.0036f,
                        line);
                    hb.Sphere(On(0.014f, my - 0.011f, 0.002f), new Vector3(0.009f, 0.011f, 0.005f), tongue, 5, 8);
                    break;
            }

            // ---- eyes drawn on the face (the eyeballs are hidden for these)
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = s * EyeX;
                switch (expr)
                {
                    case ExprLaugh: // happy closed arcs  ^ ^
                        Curve(u => new Vector2(ex + (u * 2 - 1) * 0.026f, EyeY - 0.006f + Mathf.Sin(u * Mathf.PI) * 0.014f), 8, 0.0035f,
                            0.0045f, ink, 0.003f);
                        break;
                    case ExprSputter: // squeezed shut  > <
                        Curve(u => new Vector2(ex + s * (Mathf.Abs(u * 2 - 1) * 0.036f - 0.014f), EyeY + (u * 2 - 1) * 0.012f), 6, 0.0034f,
                            0.004f, ink, 0.003f);
                        break;
                    case ExprDizzy: // spirals
                        Curve(u =>
                        {
                            float a = u * Mathf.PI * 4.5f * s, r = 0.003f + u * 0.02f;
                            return new Vector2(ex + Mathf.Cos(a) * r, EyeY + Mathf.Sin(a) * r);
                        }, 28, 0.0022f, 0.0028f, ink, 0.003f);
                        break;
                }
            }

            // ---- brows
            if (l.extra == 2) return;
            for (int s = -1; s <= 1; s += 2)
            {
                float lift = 0, arch = 0.008f, inner = 0, outer = 0, thick = 1f;
                switch (expr)
                {
                    case ExprShocked: lift = 0.015f; arch = 0.014f; break;
                    case ExprAngry:
                        inner = -0.012f;
                        outer = 0.008f;
                        arch = 0.002f;
                        thick = 1.3f;
                        break;
                    case ExprLaugh: lift = 0.008f; arch = 0.012f; break;
                    case ExprSputter:
                        inner = 0.011f;
                        outer = -0.006f;
                        arch = 0.003f;
                        thick = 1.1f;
                        break;
                    case ExprDizzy: lift = s > 0 ? 0.012f : -0.004f; arch = s > 0 ? 0.012f : 0.004f; break;
                }
                var bp = new List<Vector3>();
                var br = new List<float>();
                for (int i = 0; i <= 5; i++)
                {
                    float u = i / 5f, x = s * (0.03f + u * 0.055f);
                    float y = EyeY + 0.038f + lift + Mathf.Sin(u * Mathf.PI) * arch - u * 0.004f + Mathf.Lerp(inner, outer, u);
                    bp.Add(new Vector3(x, y, FaceZ(P, x, y) + 0.003f));
                    br.Add(0.0058f * (1.1f - u * 0.5f) * thick);
                }
                hb.Tube(bp, br, 5, browC);
            }
        }

        /// <summary>Hairline (theta limit) by longitude: low at the back, above the ears at the sides,
        /// a soft widow's peak at the front.</summary>
        static float Hairline(float ph, float frontDeg, float sideDeg, float backDeg)
        {
            float c = Mathf.Cos(ph);      // +1 front (+z), -1 back
            float s = Mathf.Abs(Mathf.Sin(ph));
            float deg = c > 0 ? Mathf.Lerp(sideDeg, frontDeg, c * c) : Mathf.Lerp(sideDeg, backDeg, c * c);
            if (c > 0.85f) deg += (c - 0.85f) * 40f; // centre parting dips a little
            deg += s * 0f;
            return deg * Mathf.Deg2Rad;
        }

        /// <summary>Beard limit (theta from the chin pole): up to the sideburns in front of the ears, only a
        /// thin strip under the jaw behind them.</summary>
        static float BeardLine(float ph)
        {
            float c = Mathf.Cos(ph);
            float deg = c >= 0.05f ? Mathf.Lerp(90f, 58f, c * c) : Mathf.Lerp(28f, 90f, Mathf.InverseLerp(-0.35f, 0.05f, c));
            return deg * Mathf.Deg2Rad;
        }

        static Vector3 Scalp(Vector3 d, float grow) => HeadShape(d, 1f) * (1.045f + grow);

        static void Hair(MB hb, CharLook l, Color32 hair)
        {
            Color32 dark = Mats.Shade(hair, 0.82f);
            switch (l.hair_)
            {
                case 1: // short, neat, slightly tousled fringe
                    Blob(hb, SkullC, d => Scalp(d, 0.02f * Mathf.Clamp01(d.y)), 14, 28,
                        (d, p) => Mix(hair, dark, Mathf.Clamp01(-d.y + 0.2f)), ph => Hairline(ph, 62, 86, 112));
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -0.07f + i * 0.045f;
                        hb.Sphere(SkullC + new Vector3(x, 0.135f - Mathf.Abs(x) * 0.25f, 0.12f), new Vector3(0.04f, 0.03f, 0.035f), hair, 5,
                            8);
                    }
                    break;
                case 2: // long: scalp + a curtain down the back past the shoulders + side strands
                    Blob(hb, SkullC, d => Scalp(d, 0.025f), 14, 28, (d, p) => hair, ph => Hairline(ph, 58, 95, 120));
                    hb.Push(SkullC + new Vector3(0, -0.05f, -0.06f));
                    Blob(hb, Vector3.zero, d => new Vector3(d.x * 0.17f, d.y * 0.2f - Mathf.Clamp01(-d.y) * 0.05f, d.z * 0.12f - 0.02f), 12,
                        20, (d, p) => Mix(hair, dark, Mathf.Clamp01(-d.y)));
                    hb.Pop();
                    for (int s = -1; s <= 1; s += 2)
                        hb.Sphere(SkullC + new Vector3(s * 0.15f, -0.05f, 0.02f), new Vector3(0.035f, 0.11f, 0.05f), hair, 6, 8);
                    if (l.hat == 0) hb.Sphere(SkullC + new Vector3(0.03f, 0.125f, 0.12f), new Vector3(0.1f, 0.04f, 0.05f), hair, 6, 10);
                    break;
                case 3: // mohawk: shaved sides (stubble shell) + a crest of spikes
                    Blob(hb, SkullC, d => Scalp(d, -0.03f), 12, 24, (d, p) => Mats.Shade(hair, 0.55f), ph => Hairline(ph, 60, 84, 110));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = Mathf.Lerp(-0.85f, 1.15f, i / 7f); // along the crest, front to back
                        var dir = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a));
                        var basep = SkullC + HeadShape(dir, 1f) * 0.98f;
                        float len = 0.1f - Mathf.Abs(i - 3.5f) * 0.012f;
                        hb.Push(basep, Quaternion.FromToRotation(Vector3.up, (dir + Vector3.up * 0.6f).normalized));
                        hb.Cone(Vector3.zero, len, 0.034f, 6, hair);
                        hb.Pop();
                    }
                    break;
                case 4: // bun on top
                    Blob(hb, SkullC, d => Scalp(d, 0.012f), 14, 28, (d, p) => hair, ph => Hairline(ph, 64, 90, 118));
                    hb.Sphere(SkullC + new Vector3(0, 0.19f, -0.05f), 0.075f, hair, 8, 12);
                    hb.Torus(SkullC + new Vector3(0, 0.15f, -0.04f), 0.05f, 0.016f, 12, 5, dark);
                    break;
                case 5: // curly: scalp + clusters of curls
                    Blob(hb, SkullC, d => Scalp(d, 0.02f), 12, 24, (d, p) => dark, ph => Hairline(ph, 60, 92, 118));
                    for (int i = 0; i < 22; i++)
                    {
                        float a = i * 2.399f, h = 0.15f + (i % 5) * 0.16f;
                        var dir = new Vector3(Mathf.Sin(a) * Mathf.Sin(h * 2.2f), Mathf.Cos(h * 2.2f), Mathf.Cos(a) * Mathf.Sin(h * 2.2f));
                        if (dir.z > 0.55f && dir.y < 0.55f) continue; // keep the forehead free
                        hb.Sphere(SkullC + HeadShape(dir, 1f) * 1.06f, 0.042f + (i % 3) * 0.007f, i % 2 == 0 ? hair : dark, 5, 7);
                    }
                    break;
            }
        }

        static void Hat(MB hb, CharLook l, Color32 acc)
        {
            switch (l.hat)
            {
                case 1: // beanie with a fold and a pom-pom
                    Blob(hb, SkullC, d => Scalp(d, 0.05f), 12, 26, (d, p) => acc, ph => Hairline(ph, 70, 80, 88));
                    hb.Torus(SkullC + new Vector3(0, 0.03f, -0.004f), 0.172f, 0.026f, 22, 6, Mats.Shade(acc, 0.85f));
                    hb.Sphere(SkullC + new Vector3(0, 0.215f, -0.02f), 0.042f, (Color32)Color.white, 6, 8);
                    break;
                case 2: // captain's hat
                    hb.Cylinder(SkullC + new Vector3(0, 0.08f, 0), 0.1f, 0.185f, 0.2f, 18, (Color32)Color.white);
                    hb.Cylinder(SkullC + new Vector3(0, 0.075f, 0.01f), 0.025f, 0.192f, 0.192f, 18, (Color32)Mats.Hex("1a2a4a"));
                    hb.Push(SkullC + new Vector3(0, 0.08f, 0.17f), Quaternion.Euler(18, 0, 0));
                    hb.Sphere(Vector3.zero, new Vector3(0.12f, 0.012f, 0.07f), (Color32)Mats.Hex("1a2a4a"), 5, 12);
                    hb.Pop();
                    hb.Box(SkullC + new Vector3(0, 0.14f, 0.19f), new Vector3(0.05f, 0.04f, 0.012f), (Color32)Mats.Hex("ffd040"));
                    break;
                case 3: // chef
                    hb.Cylinder(SkullC + new Vector3(0, 0.08f, 0), 0.1f, 0.172f, 0.18f, 14, (Color32)Color.white);
                    hb.Sphere(SkullC + new Vector3(0, 0.25f, 0), new Vector3(0.22f, 0.13f, 0.22f), (Color32)Color.white, 7, 12);
                    break;
                case 4: // top hat
                    hb.Cylinder(SkullC + new Vector3(0, 0.1f, 0), 0.02f, 0.25f, 0.25f, 16, (Color32)Mats.Hex("1a1a1a"));
                    hb.Cylinder(SkullC + new Vector3(0, 0.11f, 0), 0.22f, 0.14f, 0.15f, 16, (Color32)Mats.Hex("1a1a1a"));
                    hb.Cylinder(SkullC + new Vector3(0, 0.13f, 0), 0.04f, 0.152f, 0.152f, 16, (Color32)Mats.Hex("c03030"));
                    break;
                case 6: // baseball cap
                    Blob(hb, SkullC, d => Scalp(d, 0.035f), 10, 24, (d, p) => acc, ph => Hairline(ph, 68, 82, 92));
                    hb.Push(SkullC + new Vector3(0, 0.07f, 0.17f), Quaternion.Euler(8, 0, 0));
                    hb.Sphere(new Vector3(0, 0, 0.03f), new Vector3(0.11f, 0.012f, 0.085f), Mats.Shade(acc, 0.9f), 5, 12);
                    hb.Pop();
                    break;
                case 7: // tiara
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i - 2) * 0.3f;
                        var p = SkullC + new Vector3(Mathf.Sin(a) * 0.15f, 0.13f, Mathf.Cos(a) * 0.12f);
                        hb.Cone(p, 0.05f + (i == 2 ? 0.04f : 0), 0.012f, 4, (Color32)Mats.Hex("ffd040"));
                    }
                    hb.Push(SkullC + new Vector3(0, 0.12f, 0));
                    hb.Torus(Vector3.zero, 0.15f, 0.008f, 20, 4, (Color32)Mats.Hex("ffd040"));
                    hb.Pop();
                    break;
            }
        }

        /// <summary>Eyeballs with iris, pupil, catch-light and heavy upper lids (so the face looks relaxed
        /// instead of googly). Built around y = EyeY so a vertical scale on the parent blinks them.</summary>
        public static void Eyes(MB eb, CharLook l)
        {
            Color32 skin = (Color32)l.skin, iris = (Color32)l.eye;
            for (int s = -1; s <= 1; s += 2)
            {
                var c = new Vector3(s * EyeX, EyeY, 0.132f);
                eb.Sphere(c, new Vector3(0.031f, 0.029f, 0.021f), (Color32)Mats.Hex("fbf8f2"), 8, 10);
                eb.Sphere(c + new Vector3(s * 0.002f, -0.002f, 0.0175f), new Vector3(0.0165f, 0.0175f, 0.006f), iris, 6, 10);
                eb.Sphere(c + new Vector3(s * 0.002f, -0.002f, 0.0215f), new Vector3(0.0085f, 0.009f, 0.004f), (Color32)Mats.Hex("14141c"),
                    5, 8);
                eb.Sphere(c + new Vector3(s * 0.002f + 0.006f, 0.005f, 0.025f), 0.0034f, Mats.Glow(new Color32(255, 255, 255, 255)), 3, 5);
                // upper lid (skin) over the top of the eyeball, plus a dark lash line
                eb.Push(c + new Vector3(0, 0.014f, 0.0f), Quaternion.Euler(-22, 0, 0));
                eb.Sphere(Vector3.zero, new Vector3(0.033f, 0.016f, 0.023f), Mats.Shade(skin, 0.97f), 6, 10);
                eb.Pop();
                var lash = new List<Vector3>();
                for (int i = 0; i <= 6; i++)
                {
                    float u = i / 6f * 2f - 1f;
                    lash.Add(c + new Vector3(u * 0.03f, 0.0175f - u * u * 0.009f, 0.017f - u * u * 0.007f));
                }
                eb.Tube(lash, new[] { 0.002f, 0.003f, 0.0034f, 0.0034f, 0.0034f, 0.003f, 0.0026f }, 4, (Color32)Mats.Hex("2a1c18"));
                // soft lower lid
                eb.Push(c + new Vector3(0, -0.026f, 0.003f), Quaternion.Euler(20, 0, 0));
                eb.Sphere(Vector3.zero, new Vector3(0.029f, 0.007f, 0.017f), skin, 5, 10);
                eb.Pop();
            }
        }

        // ------------------------------------------------------------------ hands
        /// <summary>A human hand in hand space: wrist at the origin, fingers along +z, palm facing -y,
        /// thumb on the -x side (a right hand; mirror with right=false). curl 0 = open, 1 = fist.</summary>
        public static void Hand(MB mb, Vector3 at, Quaternion rot, float scale, float curl, Color32 skin, bool right = true,
            Color32? nails = null, float thumbCurl = -1f)
        {
            float sx = right ? 1f : -1f;
            int tri0 = mb.TriCount;
            mb.Push(at, rot, new Vector3(scale * sx, scale, scale));
            Color32 knuckle = Mats.Shade(skin, 0.95f);
            // wrist + palm (slightly wedge shaped, thicker at the heel)
            mb.Sphere(new Vector3(0, 0.002f, -0.004f), new Vector3(0.031f, 0.022f, 0.026f), skin, 6, 10);
            mb.RoundBox(new Vector3(0, 0, 0.042f), new Vector3(0.082f, 0.03f, 0.074f), 0.014f, skin, 2);
            mb.Sphere(new Vector3(-0.024f, -0.012f, 0.025f), new Vector3(0.024f, 0.014f, 0.028f), skin, 5, 8); // thumb pad
            mb.Sphere(new Vector3(0.024f, -0.01f, 0.022f), new Vector3(0.018f, 0.012f, 0.024f), skin, 5, 8);   // heel
            // four fingers, three segments each, getting shorter towards the pinky
            float[] fx = { -0.028f, -0.0095f, 0.0095f, 0.028f };
            float[] fl = { 0.072f, 0.079f, 0.074f, 0.058f };
            float[] fr = { 0.0105f, 0.011f, 0.0103f, 0.0092f };
            for (int i = 0; i < 4; i++)
            {
                float c = Mathf.Clamp01(curl + (i - 1.5f) * 0.04f);
                var p = new Vector3(fx[i], 0.002f, 0.078f - Mathf.Abs(i - 1.2f) * 0.004f);
                float a = 0;
                float[] seg = { 0.43f, 0.31f, 0.26f };
                float[] bend = { 0.6f, 1.0f, 0.8f };
                var pts = new List<Vector3> { p };
                var rs = new List<float> { fr[i] * 1.05f };
                mb.Sphere(p, fr[i] * 1.12f, knuckle, 5, 7);
                for (int k = 0; k < 3; k++)
                {
                    a += c * 80f * bend[k] + 4f;
                    var dir = new Vector3(0, -Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad));
                    dir.x = (i - 1.5f) * 0.05f * (1f - c);
                    p += dir.normalized * fl[i] * seg[k];
                    pts.Add(p);
                    rs.Add(fr[i] * (1f - k * 0.09f));
                    mb.Sphere(p, fr[i] * (1f - k * 0.09f) * 1.02f, k == 2 ? skin : knuckle, 4, 6);
                }
                mb.Tube(pts, rs, 6, skin, false);
                if (nails.HasValue)
                {
                    var last = pts[3];
                    var prev = pts[2];
                    var nd = (last - prev).normalized;
                    var up = Vector3.Cross(Vector3.right, nd);
                    mb.Sphere(last - nd * 0.004f + up * fr[i] * 0.7f, new Vector3(fr[i] * 0.8f, 0.002f, fr[i] * 0.9f), nails.Value, 3, 6);
                }
            }
            // thumb: two segments, swinging under the palm as the hand closes
            float tc = thumbCurl >= 0 ? thumbCurl : curl;
            var tp = new Vector3(-0.036f, -0.008f, 0.022f);
            var tdir = Vector3.Lerp(new Vector3(-0.75f, -0.25f, 0.62f), new Vector3(-0.2f, -0.75f, 0.62f), tc).normalized;
            var t1 = tp + tdir * 0.034f;
            var tdir2 = Vector3.Lerp(tdir, new Vector3(0.55f, -0.45f, 0.7f).normalized, 0.35f + tc * 0.45f).normalized;
            var t2 = t1 + tdir2 * 0.03f;
            mb.Tube(new List<Vector3> { tp, t1, t2 }, new[] { 0.0135f, 0.012f, 0.011f }, 6, skin, false);
            mb.Sphere(t1, 0.0125f, knuckle, 4, 6);
            mb.Sphere(t2, 0.0112f, skin, 4, 6);
            mb.Pop();
            if (!right) mb.FlipFrom(tri0);
        }

        /// <summary>Hand-local centre of a closed fist (where a handle passes through), at scale 1.</summary>
        public static readonly Vector3 FistCentre = new Vector3(0, -0.022f, 0.058f);
    }
}

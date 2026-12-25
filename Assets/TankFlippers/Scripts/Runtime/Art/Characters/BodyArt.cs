using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public class CharLook
    {
        public Color skin = Mats.Hex("f0c8a0"), shirt = Mats.Hex("3a8ad8"), pants = Mats.Hex("3a4a6a"), hair = Mats.Hex("6a4020"),
            shoes = Mats.Hex("3a3030"), accent = Mats.Hex("ff8a2a");
        public Color eye = Mats.Hex("6a4a2a");  // iris
        // ---- the voice that goes with the body (Voice.Of)
        public float height = 1.0f, width = 1.0f, belly = 0f;
        public bool beard, high, old;
        public bool robot;
        public int top = -1;        // the players' sleeves: 0 T-shirt, 1 button shirt, 2 sweater, 3 wetsuit (zip)
        public int hero = -1;       // playable character (HeroArt), -1 = everybody else:
        public Person npc;          // somebody from Crowd.cs, built by NpcArt
        public Color? hand, fore;   // glove / hand colour and first-person forearm, when they aren't bare skin
        public Color32 HandC => (Color32)(hand ?? (robot ? Mats.Hex("8a98a8") : skin));
        public Color32 ForeC => (Color32)(fore ?? (robot ? Mats.Hex("8a98a8") : skin));
    }

    /// <summary>What players and townsfolk share: the list of expressions, a soft blob to build with, and the players' hands (HeroArt has
    /// their cartoon ones, NpcArt everybody else).</summary>
    public static class BodyArt
    {
        /// <summary>Expressions HeroArt.FaceMesh can build (same order as the NPC Face enum).</summary>
        public const int ExprNeutral = 0, ExprShocked = 1, ExprAngry = 2, ExprLaugh = 3, ExprSputter = 4, ExprDizzy = 5,
            ExprHurt = 6, ExprCount = 7;
        /// <summary>One more for the townsfolk: the mouth in the middle of a word.</summary>
        public const int ExprTalk = 7;
        /// <summary>Expressions that draw their own closed / squeezed / spiral eyes (the eyeballs are hidden).</summary>
        public static bool ExprHidesEyes(int e) => e == ExprLaugh || e == ExprSputter || e == ExprDizzy || e == ExprHurt;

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

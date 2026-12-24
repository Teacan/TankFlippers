using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>How a room looks from the outside (set <see cref="RoomStyle.ext"/> to give a room a real exterior).</summary>
    public class ExtStyle
    {
        public int wall;                                   // 0 lap siding, 1 brick, 2 stucco, 3 vertical boards, 4 corrugated metal
        public Color wallC = Mats.Hex("f2ede2");           // main wall colour
        public Color wallC2 = Mats.Hex("d8d0c4");          // brick mortar
        public Color trim = Mats.Hex("ffffff");
        public int roof;                                   // 0 gable, 1 flat with parapet, 2 hip, 3 gambrel (barn)
        public int roofTex;                                // 0 shingles, 1 clay tiles, 2 standing-seam metal
        public Color roofC = Mats.Hex("5a4e4c");
        public Color plinth = Mats.Hex("8c8579");
        public Color shutter = Color.clear;                // alpha 0 = no shutters
        public Color awning = Color.clear;                 // alpha 0 = no striped awnings over the front windows
        public Color door = Mats.Hex("c8503a");
        public bool windowBoxes, chimney, porchLight = true, canopy = true, gutters = true, portico;
        /// <summary>Hang a door in every doorway (off where another one hangs there, the heist villa's lockable ones, and
        /// for entrances that are just open).</summary>
        public bool doorLeaf = true;
        public int skip;                                   // bitmask of walls without an exterior (shared with another room)
        /// <summary>Bitmask of walls with another part of the house built against them (a back wing): no downspouts,
        /// door steps, porch lights or canopies there, and a gable roof stops at a plain back wall (no eave over the wing).</summary>
        public int plain;
        public float pitch = 30f;
        public float parapet = 0.55f;
        public string number;
        public ExtStyle Copy() => (ExtStyle)MemberwiseClone();
    }

    /// <summary>Exteriors for rooms (textured wall skins, roofs, window and door trim) plus yard and street pieces.</summary>
    public static class HouseArt
    {
        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));
        static readonly Color32 White = new Color32(255, 255, 255, 255);
        const float T = 0.12f, S = 0.035f, D1 = T + S;   // wall thickness, skin thickness, outer skin face

        // ================================================================== textures (256 px = 1 m, world-mapped)
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

        static Texture2D NewTex(string key, out bool cached)
        {
            if (texCache.TryGetValue(key, out var t) && t != null) { cached = true; return t; }
            cached = false;
            t = new Texture2D(256, 256, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            texCache[key] = t;
            return t;
        }

        static float H(int x, int y, int s) => Tex.Hash(x, y, s);
        static float N(float x, float y, int s, float sc) => Tex.Fbm(x * sc, y * sc, s, 3);

        public static Texture2D WallTex(int type, Color c, Color c2)
        {
            string key = "ext" + type + ColorUtility.ToHtmlStringRGB(c) + ColorUtility.ToHtmlStringRGB(c2);
            var t = NewTex(key, out bool cached);
            if (cached) return t;
            var px = new Color[256 * 256];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float v = 1f;
                    Color col = c;
                    switch (type)
                    {
                        case 0: // lap siding, 6 boards a metre
                            {
                                float bh = 256f / 6f;
                                int row = (int)(y / bh);
                                float l = (y - row * bh) / bh;
                                v = Mathf.Lerp(0.86f, 1.02f, l) * (0.97f + H(row, 3, 7) * 0.05f);
                                if (l < 0.07f) v = 0.62f;
                                else if (l < 0.13f) v *= 1.06f;
                                v *= 0.97f + 0.05f * N(x / 256f, y / 32f, 3, 6f);
                                break;
                            }
                        case 1: // brick, 8 courses a metre, 4 bricks a metre
                            {
                                int row = y / 32;
                                int xo = (x + (row % 2) * 32) % 256;
                                int bi = xo / 64;
                                int lx = xo % 64, ly = y % 32;
                                if (lx < 3 || ly < 3) { col = c2; v = 0.95f + H(x, y, 5) * 0.06f; }
                                else
                                {
                                    float tone = H(bi + row * 13, row, 11);
                                    col = Color.Lerp(c, Mats.Shade(c, tone < 0.5f ? 0.82f : 1.12f), Mathf.Abs(tone - 0.5f) * 1.2f);
                                    v = 0.94f + 0.1f * N(x / 64f, y / 64f, bi + row, 3f);
                                    if (lx < 5 || ly < 5) v *= 0.9f;
                                }
                                break;
                            }
                        case 2: // stucco
                            v = 0.9f + 0.14f * N(x / 256f, y / 256f, 21, 14f) + (H(x, y, 9) - 0.5f) * 0.05f;
                            break;
                        case 3: // vertical boards, 4 a metre
                            {
                                int bi = x / 64;
                                int lx = x % 64;
                                v = (0.92f + H(bi, 1, 17) * 0.1f) * (0.9f + 0.14f * N(x / 40f, y / 256f, bi, 6f));
                                if (lx < 3) v = 0.5f;
                                else if (lx < 6) v *= 1.08f;
                                else if (lx > 60) v *= 0.85f;
                                break;
                            }
                        case 4: // corrugated metal, 10 ribs a metre, panel seams every metre
                            {
                                float r = Mathf.Sin(x / 25.6f * Mathf.PI * 2f);
                                v = 0.8f + 0.2f * (0.5f + 0.5f * r) + (r > 0.92f ? 0.08f : 0f);
                                v *= 0.95f + 0.06f * N(x / 256f, y / 256f, 4, 5f);
                                if (y < 3) v *= 0.7f;
                                break;
                            }
                    }
                    var o = col * v;
                    o.a = 1;
                    px[y * 256 + x] = o;
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        public static Texture2D RoofTex(int type, Color c)
        {
            string key = "roof" + type + ColorUtility.ToHtmlStringRGB(c);
            var t = NewTex(key, out bool cached);
            if (cached) return t;
            var px = new Color[256 * 256];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float v = 1f;
                    switch (type)
                    {
                        case 0: // asphalt shingles: 5 rows a metre, 3 tabs a metre (staggered)
                            {
                                float rh = 256f / 5f;
                                int row = (int)(y / rh);
                                float l = (y - row * rh) / rh;
                                float xo = (x + (row % 2) * 42.6f) % 256f;
                                int tab = (int)(xo / 85.33f);
                                float lx = xo - tab * 85.33f;
                                v = 0.84f + H(tab, row, 31) * 0.22f;
                                v *= 0.93f + 0.12f * H(x / 3, y / 3, 2);                 // granules
                                if (l > 0.9f) v *= 0.62f;                                  // shadow under the row above
                                else if (l < 0.1f) v *= 1.08f;
                                if (lx < 2.5f && l < 0.9f) v *= 0.7f;                      // slot between tabs
                                break;
                            }
                        case 1: // clay barrel tiles: 4 rows a metre, 5 tiles a metre
                            {
                                float rh = 64f;
                                int row = (int)(y / rh);
                                float l = (y - row * rh) / rh;
                                float cw = 51.2f;
                                float xo = x + (row % 2) * 0f;
                                int col = (int)(xo / cw);
                                float lx = (xo - col * cw) / cw;
                                v = (0.72f + 0.3f * Mathf.Sin(lx * Mathf.PI)) * (0.9f + H(col, row, 13) * 0.16f);
                                if (l > 0.86f) v *= 0.6f;
                                v *= 0.95f + 0.07f * N(x / 256f, y / 256f, 5, 8f);
                                break;
                            }
                        default: // standing-seam metal: seams every half metre
                            {
                                int lx = x % 128;
                                v = 0.88f + 0.08f * (lx / 128f) + 0.04f * N(x / 256f, y / 256f, 8, 4f);
                                if (lx < 3) v = 1.15f;
                                else if (lx < 6) v = 0.7f;
                                break;
                            }
                    }
                    var o = c * v;
                    o.a = 1;
                    px[y * 256 + x] = o;
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// <summary>World-space planar UVs (metres): walls by their horizontal axis and height, tops by x/z.</summary>
        static void WorldUV(MB mb, int from = 0)
        {
            for (int i = from; i < mb.V.Count; i++)
            {
                var n = mb.N[i];
                var p = mb.V[i];
                if (Mathf.Abs(n.y) > 0.6f) mb.UV[i] = new Vector2(p.x, p.z);
                else if (Mathf.Abs(n.x) >= Mathf.Abs(n.z)) mb.UV[i] = new Vector2(p.z, p.y);
                else mb.UV[i] = new Vector2(p.x, p.y);
            }
        }

        // ================================================================== geometry helpers
        struct Wall { public Vector3 a, dir, n; public float len; }

        static Wall Def(int w, Vector3 min, Vector3 max)
        {
            var W = new Wall();
            switch (w)
            {
                case 0:
                    W.a = new Vector3(min.x, 0, max.z);
                    W.dir = Vector3.right;
                    W.n = Vector3.forward;
                    W.len = max.x - min.x;
                    break;
                case 1:
                    W.a = new Vector3(max.x, 0, min.z);
                    W.dir = Vector3.left;
                    W.n = Vector3.back;
                    W.len = max.x - min.x;
                    break;
                case 2:
                    W.a = new Vector3(min.x, 0, min.z);
                    W.dir = Vector3.forward;
                    W.n = Vector3.left;
                    W.len = max.z - min.z;
                    break;
                default:
                    W.a = new Vector3(max.x, 0, max.z);
                    W.dir = Vector3.back;
                    W.n = Vector3.right;
                    W.len = max.z - min.z;
                    break;
            }
            return W;
        }

        static readonly int[] StartN = { 2, 3, 1, 0 }, EndN = { 3, 2, 0, 1 };

        static Vector3 P(in Wall W, float s, float y, float d) => W.a + W.dir * s + Vector3.up * y + W.n * d;
        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        static void WBox(MB mb, in Wall W, float s0, float s1, float y0, float y1, float d0, float d1, Color32 c)
        {
            if (s1 - s0 < 0.001f || y1 - y0 < 0.001f || d1 - d0 < 0.0005f) return;
            mb.Box(P(W, (s0 + s1) * 0.5f, (y0 + y1) * 0.5f, (d0 + d1) * 0.5f),
                Abs(W.dir) * (s1 - s0) + Abs(W.n) * (d1 - d0) + Vector3.up * (y1 - y0), c);
        }

        /// <summary>A polygon (fan from the first point) facing roughly <paramref name="want"/>.</summary>
        static void Poly(MB mb, IList<Vector3> pts, IList<Vector2> uv, Color32 c, Vector3 want, IList<Color32> cols = null)
        {
            var n = Vector3.Cross(pts[1] - pts[0], pts[2] - pts[0]).normalized;
            bool flip = Vector3.Dot(n, want) < 0;
            if (flip) n = -n;
            int b = mb.V.Count;
            for (int i = 0; i < pts.Count; i++) mb.Vert(pts[i], n, uv != null ? uv[i] : Vector2.zero, cols != null ? cols[i] : c);
            for (int i = 1; i < pts.Count - 1; i++)
            {
                if (flip) mb.Tri(b, b + i + 1, b + i); else mb.Tri(b, b + i, b + i + 1);
            }
        }

        static void Tri2(MB mb, Vector3 a, Vector3 b, Vector3 c, Color32 ca, Color32 cb, Color32 cc)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            int i = mb.Vert(a, n, Vector2.zero, ca), j = mb.Vert(b, n, Vector2.zero, cb), k = mb.Vert(c, n, Vector2.zero, cc);
            mb.Tri(i, j, k);
            i = mb.Vert(a, -n, Vector2.zero, ca);
            j = mb.Vert(b, -n, Vector2.zero, cb);
            k = mb.Vert(c, -n, Vector2.zero, cc);
            mb.Tri(i, k, j);
        }

        /// <summary>A box spanning two points (square section).</summary>
        public static void Beam(MB mb, Vector3 a, Vector3 b, float w, float hgt, Color32 c)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.001f) return;
            var up = Mathf.Abs(Vector3.Dot(d / len, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            mb.Push((a + b) * 0.5f, Quaternion.LookRotation(d / len, up));
            mb.Box(Vector3.zero, new Vector3(w, hgt, len), c);
            mb.Pop();
        }

        static bool Free(List<Vector4> holes, float l, float r)
        {
            foreach (var h in holes) if (r > h.x - 0.12f && l < h.y + 0.12f) return false;
            return true;
        }

        // ================================================================== the exterior
        public static void Exterior(Transform parent, Vector3 min, Vector3 max, float h, ExtStyle e, List<Vector4> openings,
            List<Vector4> windows)
        {
            var skin = new MB();
            var trim = new MB();
            var roof = new MB();
            Color32 trimC = (Color32)e.trim, plinthC = (Color32)e.plinth, stepC = Mats.Shade((Color32)e.plinth, 1.25f);
            Color32 dark = C("2a2a30"), gutterC = Mats.Shade(trimC, 0.92f), soffit = Mats.Shade(trimC, 0.86f);
            bool pitched = e.roof != 1;
            float eaveY = h + 0.14f;
            float wallTop = pitched ? eaveY : h + 0.1f + e.parapet;
            var root = new GameObject("Exterior").transform;
            root.SetParent(parent, false);
            var labels = new List<(string text, Vector3 pos, float yaw)>();

            for (int w = 0; w < 4; w++)
            {
                if ((e.skip & (1 << w)) != 0) continue;
                var W = Def(w, min, max);
                var holes = new List<Vector4>();
                if (openings != null) foreach (var o in openings)
                    if ((int)o.x == w) holes.Add(new Vector4(W.len * 0.5f + o.y - o.z * 0.5f, W.len * 0.5f + o.y + o.z * 0.5f, 0, o.w));
                if (windows != null) foreach (var o in windows)
                    if ((int)o.x == w)
                        holes.Add(new Vector4(W.len * 0.5f + o.y - o.z * 0.5f, W.len * 0.5f + o.y + o.z * 0.5f, 0.9f, 0.9f + o.w));
                holes.Sort((p, q) => p.x.CompareTo(q.x));
                // a corner next to a shared (skipped) wall is not a corner: stop halfway into the gap between the rooms
                bool cs = (e.skip & (1 << StartN[w])) == 0, ce = (e.skip & (1 << EndN[w])) == 0;
                float s0 = cs ? -D1 : -0.1f, s1 = W.len + (ce ? D1 : 0.1f), cur = s0;
                foreach (var ho in holes)
                {
                    WBox(skin, W, cur, ho.x, -0.04f, wallTop, T, D1, White);
                    WBox(skin, W, ho.x, ho.y, -0.04f, ho.z, T, D1, White);
                    WBox(skin, W, ho.x, ho.y, ho.w, wallTop, T, D1, White);
                    cur = ho.y;
                }
                WBox(skin, W, cur, s1, -0.04f, wallTop, T, D1, White);
                // plinth (stops at the doors) with a little cap
                float pc = s0 - 0.03f;
                foreach (var ho in holes) if (ho.z < 0.01f)
                {
                    WBox(trim, W, pc, ho.x, -0.04f, 0.3f, D1, D1 + 0.03f, plinthC);
                    WBox(trim, W, pc, ho.x, 0.3f, 0.34f, D1, D1 + 0.015f, Mats.Shade(plinthC, 1.1f));
                    pc = ho.y;
                }
                WBox(trim, W, pc, s1 + 0.03f, -0.04f, 0.3f, D1, D1 + 0.03f, plinthC);
                WBox(trim, W, pc, s1 + 0.03f, 0.3f, 0.34f, D1, D1 + 0.015f, Mats.Shade(plinthC, 1.1f));
                // corner boards (siding, boards, metal)
                if (e.wall == 0 || e.wall == 3 || e.wall == 4)
                {
                    if (cs) WBox(trim, W, s0 - 0.012f, s0 + 0.13f, 0.34f, wallTop, D1, D1 + 0.022f, trimC);
                    if (ce) WBox(trim, W, s1 - 0.13f, s1 + 0.012f, 0.34f, wallTop, D1, D1 + 0.022f, trimC);
                }
                // frieze under the eave / coping on the parapet
                if (pitched) WBox(trim, W, s0 - 0.01f, s1 + 0.01f, wallTop - 0.2f, wallTop, D1, D1 + 0.025f, trimC);
                else
                {
                    WBox(trim, W, s0 - 0.05f, s1 + 0.05f, wallTop, wallTop + 0.09f, -0.06f, D1 + 0.06f, trimC);
                    WBox(trim, W, s0 - 0.01f, s1 + 0.01f, h + 0.12f, h + 0.24f, D1, D1 + 0.035f, trimC);
                }
                // downspouts at the ends of the eave walls
                bool plainW = (e.plain & (1 << w)) != 0;
                if (pitched && e.gutters && w < 2 && !plainW)
                    foreach (var ds in new[] { s0 + 0.2f, s1 - 0.3f })
                    {
                        if (!Free(holes, ds - 0.1f, ds + 0.2f)) continue;
                        WBox(trim, W, ds, ds + 0.1f, 0.12f, eaveY - 0.18f, D1 + 0.02f, D1 + 0.12f, gutterC);
                        WBox(trim, W, ds, ds + 0.1f, 0.02f, 0.14f, D1 + 0.02f, D1 + 0.34f, gutterC);
                        WBox(trim, W, ds, ds + 0.1f, eaveY - 0.26f, eaveY - 0.16f, D1 + 0.02f, D1 + 0.5f, gutterC);
                    }

                foreach (var ho in holes)
                {
                    float a0 = ho.x, a1 = ho.y, y0 = ho.z, y1 = ho.w;
                    bool door = y0 < 0.01f;
                    float fw = door ? 0.11f : 0.09f;
                    // reveal lining (hides the wallpaper inside the opening) + casing
                    float rd0 = door ? 0.0f : 0.05f;
                    WBox(trim, W, a0, a0 + 0.015f, y0, y1, rd0, D1, trimC);
                    WBox(trim, W, a1 - 0.015f, a1, y0, y1, rd0, D1, trimC);
                    WBox(trim, W, a0, a1, y1 - 0.015f, y1, rd0, D1, trimC);
                    if (!door) WBox(trim, W, a0, a1, y0, y0 + 0.015f, rd0, D1, trimC);
                    WBox(trim, W, a0 - fw, a0, door ? 0 : y0, y1 + fw, D1, D1 + 0.04f, trimC);
                    WBox(trim, W, a1, a1 + fw, door ? 0 : y0, y1 + fw, D1, D1 + 0.04f, trimC);
                    WBox(trim, W, a0 - fw - 0.04f, a1 + fw + 0.04f, y1 + fw, y1 + fw + 0.08f, D1, D1 + (plainW ? 0.04f : 0.07f), trimC);
                    if (!door)
                    {
                        WBox(trim, W, a0 - fw - 0.06f, a1 + fw + 0.06f, y0 - 0.07f, y0, D1 - 0.01f, D1 + 0.12f, trimC);
                        WBox(trim, W, a0 - fw + 0.02f, a1 + fw - 0.02f, y0 - 0.16f, y0 - 0.07f, D1, D1 + 0.03f, trimC);
                        if (e.shutter.a > 0.01f)
                        {
                            float sw = Mathf.Min(0.55f, (a1 - a0) * 0.42f);
                            Color32 sc = (Color32)e.shutter, sd = Mats.Shade(sc, 0.75f);
                            for (int k = 0; k < 2; k++)
                            {
                                float l = k == 0 ? a0 - fw - 0.03f - sw : a1 + fw + 0.03f, r = l + sw;
                                if (l < s0 + 0.2f || r > s1 - 0.2f) continue;
                                bool clash = false;
                                foreach (var o2 in holes) if (!o2.Equals(ho) && r > o2.x - 0.12f && l < o2.y + 0.12f) clash = true;
                                if (clash) continue;
                                WBox(trim, W, l, r, y0, y1, D1, D1 + 0.03f, sc);
                                for (float yy = y0 + 0.07f; yy < y1 - 0.08f; yy += 0.085f)
                                    WBox(trim, W, l + 0.05f, r - 0.05f, yy, yy + 0.032f, D1 + 0.03f, D1 + 0.044f, sd);
                            }
                        }
                        if (e.windowBoxes && w != 1) WindowBox(trim, W, a0, a1, y0, new System.Random(w * 17 + (int)(a0 * 10)));
                        if (e.awning.a > 0.01f && w == 0)
                            Awning(trim, W, a0 - fw - 0.1f, a1 + fw + 0.1f, y1 + fw + 0.32f, (Color32)e.awning);
                    }
                    else if (!plainW)
                    {
                        float wd = a1 - a0;
                        WBox(trim, W, a0 - 0.3f, a1 + 0.3f, -0.04f, 0.05f, D1, D1 + 0.6f, stepC);
                        if (wd < 2.4f)
                        {
                            float ls = a0 - fw - 0.3f;
                            if (ls < s0 + 0.2f || !FreeExcept(holes, ho, ls - 0.12f, ls + 0.12f)) ls = a1 + fw + 0.3f;
                            if (e.porchLight && ls > s0 + 0.2f && ls < s1 - 0.2f && FreeExcept(holes, ho, ls - 0.12f, ls + 0.12f))
                            {
                                PorchLight(trim, W, ls, Mathf.Min(1.95f, y1 - 0.05f), dark);
                                if (!string.IsNullOrEmpty(e.number))
                                {
                                    WBox(trim, W, ls - 0.13f, ls + 0.13f, 1.32f, 1.52f, D1, D1 + 0.02f, dark);
                                    labels.Add((e.number, P(W, ls, 1.42f, D1 + 0.024f), Mathf.Atan2(W.n.x, W.n.z) * Mathf.Rad2Deg));
                                }
                            }
                            if (e.portico)
                                Canopy(trim, W, (a0 + a1) * 0.5f, wd + 2 * fw + 1.4f, y1 + fw + 0.25f, 1.9f, (Color32)e.roofC, trimC, true);
                            else if (e.canopy)
                                Canopy(trim, W, (a0 + a1) * 0.5f, wd + 2 * fw + 0.5f, y1 + fw + 0.14f, 0.95f, (Color32)e.roofC, trimC,
                                    false);
                        }
                        else if (e.wall == 3 && e.doorLeaf)
                        {
                            // the track the barn doors run on
                            float pw = wd * 0.5f + 0.06f;
                            WBox(trim, W, a0 - fw - pw, a1 + fw + pw, y1 + 0.12f, y1 + 0.22f, D1, D1 + 0.12f, dark);
                        }
                        if (e.doorLeaf && wd < 5f)
                        {
                            bool big = wd >= 2.4f, shopDoor = e.awning.a > 0.01f && e.wall != 3 || e.roof == 1 && wd >= 1.5f;
                            var kind = big
                                ? (e.wall == 3 ? AutoDoor.Kind.SlideBarn : AutoDoor.Kind.SlideGlass)
                                : shopDoor ? AutoDoor.Kind.Glass
                                : AutoDoor.Kind.Panel;
                            // hinged doors hang inside the opening, sliding ones run along the facade
                            AutoDoor.Hang(root,
                                P(W, (a0 + a1) * 0.5f, 0.02f, kind == AutoDoor.Kind.SlideBarn ? D1 + 0.1f
                                    : kind == AutoDoor.Kind.SlideGlass ? D1 + 0.075f
                                    : 0.07f), Quaternion.LookRotation(W.n), wd - (big ? 0f : 0.03f), y1 - 0.02f, kind, (Color32)e.door,
                                trimC);
                        }
                    }
                }
            }

            // ---------------------------------------------------------------- roof
            float X0 = min.x - D1, X1 = max.x + D1, Z0 = min.z - D1, Z1 = max.z + D1, cz = (min.z + max.z) * 0.5f,
                cx = (min.x + max.x) * 0.5f;
            float tp = Mathf.Tan(e.pitch * Mathf.Deg2Rad);
            var roofTex = RoofTex(e.roofTex, e.roofC);
            float ridgeY = eaveY;
            if (e.roof == 1)
            {
                // flat: membrane, a hatch and a couple of rooftop units
                trim.Box(new Vector3(cx, h + 0.13f, cz), new Vector3(X1 - X0, 0.04f, Z1 - Z0), C("6a6a70"));
                if (X1 - X0 > 8f)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        var u = new Vector3(cx + (k == 0 ? -0.3f : 0.3f) * (X1 - X0), h + 0.15f, cz - (k == 0 ? 0.6f : -0.3f));
                        trim.Box(u + new Vector3(0, 0.42f, 0), new Vector3(1.3f, 0.84f, 1.0f), C("b8bcc0"));
                        trim.Cylinder(u + new Vector3(0, 0.84f, 0), 0.04f, 0.38f, 0.38f, 14, C("4a4e54"));
                        for (int g = 0; g < 6; g++)
                            trim.Box(u + new Vector3(-0.5f + g * 0.2f, 0.42f, 0.505f), new Vector3(0.04f, 0.6f, 0.01f), C("8a8e94"));
                    }
                }
            }
            else if (e.roof == 2)
            {
                // hip: four faces meeting at a ridge
                float o = 0.45f;
                float ex0 = X0 - o, ex1 = X1 + o, ez0 = Z0 - o, ez1 = Z1 + o, ey = eaveY - o * tp, rz = (ez0 + ez1) * 0.5f;
                float hd = (ez1 - ez0) * 0.5f, rx0 = ex0 + hd, rx1 = ex1 - hd;
                if (rx1 < rx0) { rx0 = rx1 = (ex0 + ex1) * 0.5f; hd = (ex1 - ex0) * 0.5f; }
                float ry = ey + hd * tp;
                ridgeY = ry;
                Vector3 FL = new Vector3(ex0, ey, ez1), FR = new Vector3(ex1, ey, ez1), BL = new Vector3(ex0, ey, ez0),
                    BR = new Vector3(ex1, ey, ez0);
                Vector3 RL = new Vector3(rx0, ry, rz), RR = new Vector3(rx1, ry, rz);
                float sinP = Mathf.Sin(e.pitch * Mathf.Deg2Rad);
                void Face(Vector3[] pts, Vector3 eaveDir, Vector3 want)
                {
                    var uv = new Vector2[pts.Length];
                    for (int i = 0; i < pts.Length; i++)
                        uv[i] = new Vector2(Vector3.Dot(pts[i], eaveDir), (pts[i].y - ey) / Mathf.Max(0.1f, sinP));
                    Poly(roof, pts, uv, White, want);
                }
                Face(new[] { FL, FR, RR, RL }, Vector3.right, new Vector3(0, 1, 1));
                Face(new[] { BR, BL, RL, RR }, Vector3.left, new Vector3(0, 1, -1));
                if (rx0 > ex0 + 0.01f) Face(new[] { BL, FL, RL }, Vector3.forward, new Vector3(-1, 1, 0));
                if (rx1 < ex1 - 0.01f) Face(new[] { FR, BR, RR }, Vector3.back, new Vector3(1, 1, 0));
                trim.Box(new Vector3((ex0 + ex1) * 0.5f, ey - 0.02f, rz), new Vector3(ex1 - ex0, 0.03f, ez1 - ez0), soffit);
                Color32 fas = trimC, cap = Mats.Shade((Color32)e.roofC, 0.78f);
                trim.Box(new Vector3((ex0 + ex1) * 0.5f, ey - 0.05f, ez1), new Vector3(ex1 - ex0 + 0.06f, 0.16f, 0.06f), fas);
                trim.Box(new Vector3((ex0 + ex1) * 0.5f, ey - 0.05f, ez0), new Vector3(ex1 - ex0 + 0.06f, 0.16f, 0.06f), fas);
                trim.Box(new Vector3(ex0, ey - 0.05f, rz), new Vector3(0.06f, 0.16f, ez1 - ez0 + 0.06f), fas);
                trim.Box(new Vector3(ex1, ey - 0.05f, rz), new Vector3(0.06f, 0.16f, ez1 - ez0 + 0.06f), fas);
                if (rx1 > rx0) Beam(trim, RL + Vector3.up * 0.04f, RR + Vector3.up * 0.04f, 0.16f, 0.1f, cap);
                foreach (var (a, b) in new[] { (FL, RL), (BL, RL), (FR, RR), (BR, RR) })
                    Beam(trim, a + Vector3.up * 0.05f, b + Vector3.up * 0.05f, 0.14f, 0.08f, cap);
                if (e.gutters)
                {
                    trim.Box(new Vector3((ex0 + ex1) * 0.5f, ey - 0.1f, ez1 + 0.08f), new Vector3(ex1 - ex0, 0.1f, 0.12f), gutterC);
                    trim.Box(new Vector3((ex0 + ex1) * 0.5f, ey - 0.1f, ez0 - 0.08f), new Vector3(ex1 - ex0, 0.1f, 0.12f), gutterC);
                }
            }
            else
            {
                // gable / gambrel: a profile across z extruded along x, gables filled with the wall
                float o = 0.42f, orake = 0.32f;
                var prof = new List<Vector2>();
                if (e.roof == 3)
                {
                    float t1 = Mathf.Tan(58f * Mathf.Deg2Rad), t2 = Mathf.Tan(24f * Mathf.Deg2Rad);
                    float half = Z1 - cz, kd = half * 0.4f, ky = eaveY + kd * t1, ry = ky + (half - kd) * t2;
                    o = 0.3f;
                    prof.Add(new Vector2(Z1 + o, eaveY - o * t1));
                    prof.Add(new Vector2(Z1 - kd, ky));
                    prof.Add(new Vector2(cz, ry));
                    prof.Add(new Vector2(Z0 + kd, ky));
                    prof.Add(new Vector2(Z0 - o, eaveY - o * t1));
                    ridgeY = ry;
                }
                else
                {
                    float ry = eaveY + (Z1 - cz) * tp;
                    prof.Add(new Vector2(Z1 + o, eaveY - o * tp));
                    prof.Add(new Vector2(cz, ry));
                    prof.Add(new Vector2(Z0 - o, eaveY - o * tp));
                    ridgeY = ry;
                }
                // a wing against the back wall: the roof stops at the wall line, the wing's flat roof runs on under it
                bool plainBack = (e.plain & 2) != 0;
                if (plainBack) prof[prof.Count - 1] = new Vector2(Z0, eaveY);
                float xl = X0 - orake, xr = X1 + orake;
                const float th = 0.13f;
                int n = prof.Count;
                var dist = new float[n];
                for (int i = 1; i < n; i++) dist[i] = dist[i - 1] + Vector2.Distance(prof[i - 1], prof[i]);
                float total = dist[n - 1];
                for (int i = 0; i < n - 1; i++)
                {
                    var p = prof[i];
                    var q = prof[i + 1];
                    float vp = Mathf.Min(dist[i], total - dist[i]), vq = Mathf.Min(dist[i + 1], total - dist[i + 1]);
                    var A = new Vector3(xl, p.y, p.x);
                    var B = new Vector3(xr, p.y, p.x);
                    var Cq = new Vector3(xr, q.y, q.x);
                    var Dq = new Vector3(xl, q.y, q.x);
                    Poly(roof, new[] { A, B, Cq, Dq },
                        new[] { new Vector2(xl, vp), new Vector2(xr, vp), new Vector2(xr, vq), new Vector2(xl, vq) }, White, Vector3.up);
                    var dn = Vector3.down * th;
                    Poly(trim, new[] { A + dn, B + dn, Cq + dn, Dq + dn }, null, soffit, Vector3.down);
                    Poly(trim, new[] { A, A + dn, Dq + dn, Dq }, null, trimC, Vector3.left);     // rake boards
                    Poly(trim, new[] { B, B + dn, Cq + dn, Cq }, null, trimC, Vector3.right);
                }
                // fascia on both eaves, ridge cap
                foreach (int i in new[] { 0, n - 1 })
                {
                    if (plainBack && i == n - 1) continue;
                    var p = prof[i];
                    float zz = p.x + (i == 0 ? 0.02f : -0.02f);
                    trim.Box(new Vector3((xl + xr) * 0.5f, p.y - th * 0.5f, zz), new Vector3(xr - xl + 0.02f, th + 0.04f, 0.05f), trimC);
                    if (e.gutters)
                        trim.Box(new Vector3((xl + xr) * 0.5f, p.y - th - 0.02f, p.x + (i == 0 ? 0.09f : -0.09f)),
                            new Vector3(xr - xl, 0.1f, 0.13f), gutterC);
                }
                int top = 0;
                for (int i = 1; i < n; i++) if (prof[i].y > prof[top].y) top = i;
                trim.Box(new Vector3((xl + xr) * 0.5f, prof[top].y + 0.03f, prof[top].x), new Vector3(xr - xl + 0.04f, 0.08f, 0.22f),
                    Mats.Shade((Color32)e.roofC, 0.75f));
                // gables in the wall material
                foreach (int w in new[] { 2, 3 })
                {
                    if ((e.skip & (1 << w)) != 0) continue;
                    float x = w == 2 ? X0 : X1;
                    var pts = new List<Vector3> { new Vector3(x, eaveY - 0.06f, cz) };
                    pts.Add(new Vector3(x, eaveY - 0.06f, Z1));
                    for (int i = 1; i < n - 1; i++) pts.Add(new Vector3(x, prof[i].y - th, prof[i].x));
                    pts.Add(new Vector3(x, eaveY - 0.06f, Z0));
                    Poly(skin, pts, null, White, w == 2 ? Vector3.left : Vector3.right);
                    // a round vent in the gable
                    float vy = Mathf.Lerp(eaveY, prof[top].y, 0.45f);
                    trim.Push(new Vector3(x, vy, cz), Quaternion.Euler(0, 0, 90));
                    trim.Cylinder(new Vector3(0, w == 2 ? -0.02f : -0.01f, 0), 0.03f, 0.24f, 0.24f, 16, trimC);
                    trim.Pop();
                    for (int k = -2; k <= 2; k++)
                        trim.Box(new Vector3(x + (w == 2 ? -0.025f : 0.025f), vy + k * 0.07f, cz),
                            new Vector3(0.012f, 0.025f, 0.36f - Mathf.Abs(k) * 0.06f), Mats.Shade(trimC, 0.7f));
                }
            }
            if (pitched && e.chimney)
            {
                float chx = X1 - 1.3f, chz = cz - (Z1 - cz) * 0.4f;
                Color32 brick = C("9a4a36");
                trim.Box(new Vector3(chx, (eaveY + ridgeY + 0.6f) * 0.5f, chz), new Vector3(0.6f, ridgeY + 0.6f - eaveY, 0.6f), brick);
                for (float yy = eaveY + 0.2f; yy < ridgeY + 0.6f; yy += 0.24f)
                    trim.Box(new Vector3(chx, yy, chz), new Vector3(0.61f, 0.025f, 0.61f), Mats.Shade(brick, 0.8f));
                trim.Box(new Vector3(chx, ridgeY + 0.64f, chz), new Vector3(0.72f, 0.08f, 0.72f), C("b8b4ac"));
                trim.Cylinder(new Vector3(chx - 0.12f, ridgeY + 0.68f, chz), 0.22f, 0.08f, 0.07f, 10, C("c87a4a"));
                trim.Cylinder(new Vector3(chx + 0.14f, ridgeY + 0.68f, chz), 0.16f, 0.08f, 0.07f, 10, C("c87a4a"));
            }

            WorldUV(skin);
            var wm = Mats.Toon(Color.white, WallTex(e.wall, e.wallC, e.wallC2), false, 0.1f, 0f, "extwall");
            Mats.Behind(wm, 17);
            Mats.MakeObj("ExtWalls", skin.ToMesh("extwalls"), wm, root);
            var rm = Mats.Toon(Color.white, roofTex, false, 0.12f, 0f, "extroof");
            Mats.Behind(rm, 3);
            if (roof.VertCount > 0) Mats.MakeObj("ExtRoof", roof.ToMesh("extroof"), rm, root);
            Mats.MakeObj("ExtTrim", trim.ToMesh("exttrim"), Mats.Behind(Mats.Toon(Color.white, tag: "exttrim"), 2), root);
            foreach (var (text, pos, yaw) in labels) Locations.Label(root, text, pos, yaw, 0.16f, Color.white);
        }

        static bool FreeExcept(List<Vector4> holes, Vector4 self, float l, float r)
        {
            foreach (var h in holes) if (!h.Equals(self) && r > h.x - 0.12f && l < h.y + 0.12f) return false;
            return true;
        }

        static void WindowBox(MB mb, in Wall W, float a0, float a1, float y0, System.Random rng)
        {
            Color32 box = C("7a5236"), soil = C("4a3424");
            WBox(mb, W, a0 - 0.02f, a1 + 0.02f, y0 - 0.38f, y0 - 0.17f, D1, D1 + 0.22f, box);
            WBox(mb, W, a0, a1, y0 - 0.2f, y0 - 0.16f, D1 + 0.02f, D1 + 0.2f, soil);
            Color32[] fl = { C("ff5a7a"), C("ffd040"), C("ff8a3a"), C("c070ff"), C("ffffff"), C("ff4060") };
            for (float s = a0 + 0.07f; s < a1 - 0.04f; s += 0.11f)
            {
                var c = P(W, s, y0 - 0.14f, D1 + 0.11f);
                mb.Sphere(c, new Vector3(0.08f, 0.07f, 0.08f), Mats.Shade(C("4a9a3a"), 0.85f + (float)rng.NextDouble() * 0.3f), 4, 6);
                mb.Sphere(c + new Vector3(0, 0.07f, 0) + W.n * 0.03f, 0.035f, fl[rng.Next(fl.Length)], 4, 6);
            }
        }

        static void Awning(MB mb, in Wall W, float a0, float a1, float top, Color32 col)
        {
            float wdt = a1 - a0, outD = 0.85f, drop = 0.5f, val = 0.18f;
            int n = Mathf.Max(4, Mathf.RoundToInt(wdt / 0.26f));
            float sw = wdt / n;
            for (int i = 0; i < n; i++)
            {
                Color32 c = i % 2 == 0 ? col : C("f8f4ea");
                Vector3 p0 = P(W, a0 + i * sw, top, D1), p1 = P(W, a0 + (i + 1) * sw, top, D1);
                Vector3 p2 = P(W, a0 + (i + 1) * sw, top - drop, D1 + outD), p3 = P(W, a0 + i * sw, top - drop, D1 + outD);
                mb.QuadFace(p0, p3, p2, p1, c, true);
                mb.QuadFace(p3, p3 + Vector3.down * val, p2 + Vector3.down * val, p2, c, true);
            }
            foreach (var s in new[] { a0, a1 })
            {
                Tri2(mb, P(W, s, top, D1), P(W, s, top - drop, D1 + outD), P(W, s, top - drop, D1), col, col, col);
                Beam(mb, P(W, s, top - drop - 0.02f, D1), P(W, s, top - drop - 0.02f, D1 + outD), 0.025f, 0.025f, C("4a4a50"));
            }
        }

        static void PorchLight(MB mb, in Wall W, float s, float y, Color32 dark)
        {
            WBox(mb, W, s - 0.06f, s + 0.06f, y - 0.12f, y + 0.08f, D1, D1 + 0.02f, dark);
            WBox(mb, W, s - 0.015f, s + 0.015f, y - 0.01f, y + 0.02f, D1 + 0.02f, D1 + 0.09f, dark);
            WBox(mb, W, s - 0.06f, s + 0.06f, y - 0.2f, y - 0.03f, D1 + 0.07f, D1 + 0.19f, G("ffe2a0"));
            WBox(mb, W, s - 0.08f, s + 0.08f, y - 0.03f, y + 0.02f, D1 + 0.05f, D1 + 0.21f, dark);
            WBox(mb, W, s - 0.07f, s + 0.07f, y - 0.23f, y - 0.2f, D1 + 0.06f, D1 + 0.2f, dark);
            foreach (var ds in new[] { -0.062f, 0.062f }) foreach (var dd in new[] { 0.068f, 0.192f })
                    mb.Box(P(W, s + ds, y - 0.115f, D1 + dd), new Vector3(0.012f, 0.18f, 0.012f), dark);
        }

        /// <summary>A small gable canopy over a door (or a portico on columns), ridge pointing away from the wall.</summary>
        static void Canopy(MB mb, in Wall W, float s, float width, float y, float outD, Color32 roofC, Color32 trimC, bool columns)
        {
            float half = width * 0.5f, pitch = columns ? 24f : 28f, rise = half * Mathf.Tan(pitch * Mathf.Deg2Rad);
            mb.Push(P(W, s, y, D1), Quaternion.LookRotation(W.n));
            for (int k = -1; k <= 1; k += 2)
            {
                float slab = half / Mathf.Cos(pitch * Mathf.Deg2Rad) + 0.08f;
                mb.Push(new Vector3(k * half * 0.5f, rise * 0.5f + 0.04f, outD * 0.5f), Quaternion.Euler(0, 0, -k * pitch));
                mb.Box(Vector3.zero, new Vector3(slab, 0.06f, outD + 0.06f), roofC);
                mb.Box(new Vector3(0, -0.05f, outD * 0.5f + 0.01f), new Vector3(slab, 0.06f, 0.04f), trimC);
                mb.Pop();
            }
            Tri2(mb, new Vector3(-half, 0, outD), new Vector3(half, 0, outD), new Vector3(0, rise, outD), trimC, trimC, trimC);
            mb.Box(new Vector3(0, -0.04f, outD - 0.02f), new Vector3(width, 0.1f, 0.08f), trimC);
            mb.Box(new Vector3(0, rise + 0.08f, outD * 0.5f), new Vector3(0.1f, 0.06f, outD + 0.08f), Mats.Shade(roofC, 0.8f));
            if (columns)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    float x = k * (half - 0.22f), z = outD - 0.25f;
                    mb.Box(new Vector3(x, -y + 0.06f, z), new Vector3(0.36f, 0.12f, 0.36f), trimC);
                    mb.Cylinder(new Vector3(x, -y + 0.12f, z), y - 0.32f, 0.13f, 0.11f, 14, trimC);
                    mb.Box(new Vector3(x, -0.14f, z), new Vector3(0.32f, 0.12f, 0.32f), trimC);
                    mb.Box(new Vector3(x, -0.04f, z), new Vector3(0.38f, 0.08f, 0.38f), trimC);
                }
                mb.Box(new Vector3(0, -y + 0.04f, outD * 0.5f), new Vector3(width, 0.12f, outD + 0.1f), C("d8d0c4"));
            }
            else
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    mb.Push(new Vector3(k * (half - 0.1f), -0.22f, 0.24f), Quaternion.Euler(-45, 0, 0));
                    mb.Box(Vector3.zero, new Vector3(0.06f, 0.06f, 0.62f), trimC);
                    mb.Pop();
                }
            }
            mb.Pop();
        }

        // ================================================================== yard & street pieces (origin bottom centre)
        /// <summary>A clipped box hedge: a slightly flared, softly rounded block. The leaves come from
        /// <see cref="HedgeMat"/>'s texture (tinted by the vertex colour) instead of geometry bumps, which the outline
        /// pass used to ink into a row of bubbles.</summary>
        public static MB Hedge(float len, float hgt, float depth, System.Random rng, Color32 leaf)
        {
            var mb = new MB();
            var c = Mats.Shade(leaf, 0.95f + (float)rng.NextDouble() * 0.1f);
            mb.RoundBox(new Vector3(0, hgt * 0.42f, 0), new Vector3(len, hgt * 0.84f, depth * 0.92f), 0.06f, Mats.Shade(c, 0.86f), 2);
            mb.RoundBox(new Vector3(0, hgt * 0.62f, 0), new Vector3(len + 0.04f, hgt * 0.76f, depth), 0.09f, c, 2);
            WorldUV(mb);
            for (int i = 0; i < mb.UV.Count; i++) mb.UV[i] *= 1.6f;
            return mb;
        }

        static Material hedgeMat;

        /// <summary>Toon material with a tileable leaf texture (grey, so the vertex colour sets the green).</summary>
        public static Material HedgeMat
        {
            get
            {
                if (hedgeMat != null) return hedgeMat;
                var t = NewTex("hedgeleaves", out bool cached);
                if (!cached)
                {
                    const int P = 256;
                    var px = new Color[P * P];
                    float Noise(float x, float y, int per, int seed)
                    {
                        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
                        float fx = x - xi, fy = y - yi;
                        fx = fx * fx * (3 - 2 * fx);
                        fy = fy * fy * (3 - 2 * fy);
                        float H(int i, int j) => Tex.Hash(((i % per) + per) % per, ((j % per) + per) % per, seed);
                        return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), fx), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), fx), fy);
                    }
                    for (int y = 0; y < P; y++)
                        for (int x = 0; x < P; x++)
                        {
                            float u = x / (float)P, v = y / (float)P;
                            float clumps = Noise(u * 8, v * 8, 8, 3) * 0.6f + Noise(u * 16, v * 16, 16, 5) * 0.4f;
                            float leaves = Noise(u * 48, v * 48, 48, 9);
                            float g = 0.62f + clumps * 0.28f + (leaves - 0.5f) * 0.22f;
                            if (leaves > 0.82f) g += 0.12f;          // sunlit leaf tips
                            if (leaves < 0.18f) g -= 0.14f;          // gaps between leaves
                            px[y * P + x] = new Color(g, g * 1.02f, g * 0.96f, 1);
                        }
                    t.SetPixels(px);
                    t.Apply(true);
                }
                hedgeMat = Mats.Toon(Color.white, t, false, 0.18f, 0.02f, "hedge");
                return hedgeMat;
            }
        }

        public static void Flowers(MB mb, Vector3 at, float len, float depth, System.Random rng)
        {
            rng = new System.Random(rng.Next());
            if (NatureArt.FlowerPatch(mb, rng, at, len, depth, 12f, depth < 0.2f ? 0.3f : 0.5f)) return;
            Color32[] fl = { C("ff5a7a"), C("ffd040"), C("ff8a3a"), C("c070ff"), C("ffffff"), C("5a8aff") };
            int n = Mathf.RoundToInt(len * depth * 26);
            for (int i = 0; i < n; i++)
            {
                var p = at + new Vector3(((float)rng.NextDouble() - 0.5f) * len, 0, ((float)rng.NextDouble() - 0.5f) * depth);
                float h = 0.14f + (float)rng.NextDouble() * 0.16f;
                mb.Cylinder(p, h, 0.008f, 0.006f, 3, C("3a7a2a"), false);
                mb.Sphere(p + Vector3.up * h, 0.035f + (float)rng.NextDouble() * 0.015f, fl[rng.Next(fl.Length)], 3, 5);
                if (i % 2 == 0) mb.Sphere(p + Vector3.up * 0.05f, new Vector3(0.07f, 0.05f, 0.07f), C("4a9a3a"), 3, 5);
            }
        }

        public static MB Mailbox(Color32 body)
        {
            var mb = new MB();
            mb.Box(new Vector3(0, 0.55f, 0), new Vector3(0.09f, 1.1f, 0.09f), C("8a6a4a"));
            mb.Box(new Vector3(0, 1.12f, 0), new Vector3(0.26f, 0.2f, 0.48f), body);
            mb.Push(new Vector3(0, 1.22f, 0), Quaternion.Euler(90, 0, 0));
            mb.Cylinder(new Vector3(0, -0.24f, 0), 0.48f, 0.13f, 0.13f, 12, body);
            mb.Pop();
            mb.Box(new Vector3(0, 1.17f, 0.245f), new Vector3(0.22f, 0.26f, 0.012f), Mats.Shade(body, 0.85f));
            mb.Box(new Vector3(0.145f, 1.28f, -0.05f), new Vector3(0.015f, 0.26f, 0.05f), C("e83a2a"));
            mb.Box(new Vector3(0.145f, 1.38f, 0.0f), new Vector3(0.015f, 0.08f, 0.14f), C("e83a2a"));
            return mb;
        }

        /// <summary>A street light. Named objects must avoid "Lamp" (the light switch dims every "Lamp").</summary>
        public static MB StreetLight(bool lit)
        {
            var mb = new MB();
            Color32 pole = C("3a4a44");
            mb.Cylinder(Vector3.zero, 0.45f, 0.15f, 0.12f, 10, pole);
            mb.Cylinder(new Vector3(0, 0.45f, 0), 3.75f, 0.07f, 0.05f, 10, pole);
            mb.Sphere(new Vector3(0, 4.22f, 0), 0.08f, pole, 5, 7);
            Beam(mb, new Vector3(0, 4.15f, 0), new Vector3(0, 4.28f, 0.95f), 0.06f, 0.06f, pole);
            mb.RoundBox(new Vector3(0, 4.26f, 1.05f), new Vector3(0.34f, 0.12f, 0.5f), 0.04f, pole, 2);
            mb.Box(new Vector3(0, 4.19f, 1.05f), new Vector3(0.26f, 0.03f, 0.4f), lit ? G("fff2c8") : C("e8e8e0"));
            return mb;
        }

        public static MB Bench(Color32 wood)
        {
            var mb = new MB();
            Color32 iron = C("2a2e34");
            for (int i = 0; i < 3; i++) mb.Box(new Vector3(0, 0.45f, -0.12f + i * 0.13f), new Vector3(1.6f, 0.04f, 0.1f), wood);
            for (int i = 0; i < 2; i++) mb.Box(new Vector3(0, 0.62f + i * 0.14f, -0.24f), new Vector3(1.6f, 0.1f, 0.035f), wood);
            foreach (var x in new[] { -0.7f, 0.7f })
            {
                mb.Box(new Vector3(x, 0.22f, 0.12f), new Vector3(0.05f, 0.44f, 0.05f), iron);
                mb.Box(new Vector3(x, 0.4f, -0.2f), new Vector3(0.05f, 0.8f, 0.05f), iron);
                mb.Box(new Vector3(x, 0.43f, -0.04f), new Vector3(0.05f, 0.04f, 0.4f), iron);
            }
            return mb;
        }

        public static MB Planter(System.Random rng, Color32 pot)
        {
            var mb = new MB();
            mb.Cylinder(Vector3.zero, 0.5f, 0.26f, 0.32f, 12, pot);
            mb.Cylinder(new Vector3(0, 0.46f, 0), 0.06f, 0.34f, 0.34f, 12, Mats.Shade(pot, 0.85f));
            mb.Sphere(new Vector3(0, 0.75f, 0), new Vector3(0.36f, 0.4f, 0.36f), C("4a9a3a"), 6, 8);
            mb.Sphere(new Vector3(0.12f, 0.92f, 0.05f), new Vector3(0.2f, 0.22f, 0.2f), C("5aaa44"), 5, 7);
            Flowers(mb, new Vector3(0, 0.78f, 0.2f), 0.4f, 0.15f, rng);
            return mb;
        }

        public static MB HayBale()
        {
            var mb = new MB();
            mb.Push(new Vector3(0, 0.6f, 0), Quaternion.Euler(0, 0, 90));
            mb.Cylinder(new Vector3(0, -0.6f, 0), 1.2f, 0.6f, 0.6f, 16, C("e0c060"));
            mb.Pop();
            for (int k = -1; k <= 1; k += 2)
            {
                mb.Push(new Vector3(k * 0.3f, 0.6f, 0), Quaternion.Euler(0, 0, 90));
                mb.Torus(Vector3.zero, 0.6f, 0.012f, 20, 3, C("b09040"));
                mb.Pop();
            }
            return mb;
        }

        public static MB RailFence(float len, Color32 wood)
        {
            var mb = new MB();
            for (float x = -len * 0.5f; x <= len * 0.5f + 0.01f; x += 2.2f)
                mb.Box(new Vector3(Mathf.Min(x, len * 0.5f), 0.6f, 0), new Vector3(0.12f, 1.2f, 0.12f), Mats.Shade(wood, 0.85f));
            mb.Box(new Vector3(0, 0.5f, 0.07f), new Vector3(len, 0.1f, 0.05f), wood);
            mb.Box(new Vector3(0, 0.95f, 0.07f), new Vector3(len, 0.1f, 0.05f), wood);
            return mb;
        }

        /// <summary>Scattered grass tufts (blades with a dark base and a light tip). <paramref name="ok"/> filters spots.</summary>
        public static MB GrassTufts(System.Random rng, Rect area, int count, Color32 baseC, Color32 tipC,
            System.Func<float, float, bool> ok)
        {
            var mb = new MB();
            int placed = 0;
            for (int tries = 0; tries < count * 4 && placed < count; tries++)
            {
                float x = area.xMin + (float)rng.NextDouble() * area.width, z = area.yMin + (float)rng.NextDouble() * area.height;
                if (!ok(x, z)) continue;
                placed++;
                int blades = 3 + rng.Next(3);
                float hh = 0.1f + (float)rng.NextDouble() * 0.14f;
                for (int b = 0; b < blades; b++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, lean = 0.03f + (float)rng.NextDouble() * 0.06f,
                        wdt = 0.018f + (float)rng.NextDouble() * 0.012f;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var side = new Vector3(-d.z, 0, d.x) * wdt;
                    var p = new Vector3(x, 0, z) + d * 0.02f;
                    var tip = p + Vector3.up * hh * (0.75f + (float)rng.NextDouble() * 0.5f) + d * lean;
                    Tri2(mb, p - side, p + side, tip, baseC, baseC, tipC);
                }
            }
            return mb;
        }

        /// <summary>A whole little house for the backdrop (front faces +z, origin front centre).</summary>
        public static MB NeighborHouse(System.Random rng, bool night, out float doorX)
        {
            var mb = new MB();
            Color32[] walls = { C("f4e8d0"), C("cfe0ec"), C("f0d0c8"), C("d8e8c8"), C("f8f4ec"), C("e8d0a0"), C("c8c0d8") };
            Color32[] roofs = { C("5a4a48"), C("4a5260"), C("8a4a3a"), C("3a4038"), C("6a5a50") };
            Color32[] doors = { C("c84a3a"), C("2a5a8a"), C("3a6a3a"), C("f0c040"), C("5a3a2a") };
            Color32 wall = walls[rng.Next(walls.Length)], roofC = roofs[rng.Next(roofs.Length)], doorC = doors[rng.Next(doors.Length)],
                trimC = C("fbf8f2");
            bool two = rng.NextDouble() < 0.35;
            float w = 6.5f + (float)rng.NextDouble() * 2.5f, d = 6f + (float)rng.NextDouble() * 1.5f, h = two ? 5.4f : 2.9f;
            mb.Box(new Vector3(0, h * 0.5f, -d * 0.5f), new Vector3(w, h, d), wall);
            mb.Box(new Vector3(0, 0.16f, -d * 0.5f), new Vector3(w + 0.08f, 0.32f, d + 0.08f), C("8c8579"));
            for (float y = 0.5f; y < h - 0.1f; y += 0.22f)
                mb.Box(new Vector3(0, y, 0.004f), new Vector3(w, 0.018f, 0.01f), Mats.Shade(wall, 0.88f));
            mb.Box(new Vector3(-w * 0.5f + 0.06f, h * 0.5f, 0.01f), new Vector3(0.12f, h, 0.03f), trimC);
            mb.Box(new Vector3(w * 0.5f - 0.06f, h * 0.5f, 0.01f), new Vector3(0.12f, h, 0.03f), trimC);
            doorX = ((float)rng.NextDouble() - 0.5f) * w * 0.3f;
            int floors = two ? 2 : 1;
            Color32 glassDay = C("8ab8d8"), glassNight = G("ffd890"), glassDark = C("2a3450");
            for (int f = 0; f < floors; f++)
            {
                int nwin = Mathf.Max(2, Mathf.FloorToInt(w / 2.1f));
                for (int i = 0; i < nwin; i++)
                {
                    float x = -w * 0.5f + w * (i + 0.5f) / nwin;
                    if (f == 0 && Mathf.Abs(x - doorX) < 1.0f) continue;
                    float y = 1.45f + f * 2.6f;
                    mb.Box(new Vector3(x, y, 0.03f), new Vector3(1.0f, 1.2f, 0.05f), trimC);
                    Color32 g = night ? (rng.NextDouble() < 0.55 ? glassNight : glassDark) : glassDay;
                    mb.Box(new Vector3(x, y, 0.05f), new Vector3(0.82f, 1.02f, 0.03f), g);
                    mb.Box(new Vector3(x, y, 0.07f), new Vector3(0.05f, 1.02f, 0.02f), trimC);
                    mb.Box(new Vector3(x, y, 0.07f), new Vector3(0.82f, 0.05f, 0.02f), trimC);
                    mb.Box(new Vector3(x, y - 0.63f, 0.08f), new Vector3(1.12f, 0.06f, 0.14f), trimC);
                }
            }
            mb.Box(new Vector3(doorX, 1.1f, 0.03f), new Vector3(1.2f, 2.3f, 0.05f), trimC);
            mb.Box(new Vector3(doorX, 1.05f, 0.05f), new Vector3(0.95f, 2.1f, 0.04f), doorC);
            mb.Sphere(new Vector3(doorX + 0.36f, 1.0f, 0.09f), 0.04f, C("e8c050"), 4, 6);
            mb.Box(new Vector3(doorX, 0.04f, 0.4f), new Vector3(1.5f, 0.08f, 0.8f), C("b8b2a8"));
            mb.Box(new Vector3(doorX + 0.8f, 1.95f, 0.08f), new Vector3(0.12f, 0.18f, 0.12f), night ? G("ffe2a0") : C("2a2a30"));
            // gable roof along x
            float o = 0.4f, pitch = 32f, tp = Mathf.Tan(pitch * Mathf.Deg2Rad), half = d * 0.5f + o;
            float slab = half / Mathf.Cos(pitch * Mathf.Deg2Rad);
            for (int k = -1; k <= 1; k += 2)
            {
                mb.Push(new Vector3(0, h + (half - o) * tp * 0.5f - o * tp * 0.5f + 0.06f, -d * 0.5f + k * half * 0.5f),
                    Quaternion.Euler(k * pitch, 0, 0));
                mb.Box(Vector3.zero, new Vector3(w + 0.6f, 0.12f, slab), roofC);
                mb.Pop();
            }
            float ridgeY = h + (d * 0.5f) * tp;
            for (int k = -1; k <= 1; k += 2)
            {
                float x = k * w * 0.5f;
                Tri2(mb, new Vector3(x, h, 0), new Vector3(x, h, -d), new Vector3(x, ridgeY, -d * 0.5f), wall, wall, wall);
            }
            mb.Box(new Vector3(0, ridgeY + 0.08f, -d * 0.5f), new Vector3(w + 0.64f, 0.08f, 0.2f), Mats.Shade(roofC, 0.75f));
            mb.Box(new Vector3(0, h - 0.06f, 0.02f), new Vector3(w + 0.02f, 0.14f, 0.04f), trimC);
            if (rng.NextDouble() < 0.5)
            {
                float chx = w * 0.3f;
                mb.Box(new Vector3(chx, ridgeY, -d * 0.65f), new Vector3(0.55f, 1.4f, 0.55f), C("9a4a36"));
                mb.Box(new Vector3(chx, ridgeY + 0.72f, -d * 0.65f), new Vector3(0.65f, 0.08f, 0.65f), C("b8b4ac"));
            }
            return mb;
        }

        /// <summary>A striped lighthouse tower with a glowing lantern room.</summary>
        public static MB LighthouseTower(float height, bool lit)
        {
            var mb = new MB();
            int bands = 6;
            float r0 = 1.5f, r1 = 1.0f;
            for (int i = 0; i < bands; i++)
            {
                float a = (float)i / bands, b = (float)(i + 1) / bands;
                mb.Cylinder(new Vector3(0, a * height, 0), (b - a) * height, Mathf.Lerp(r0, r1, a), Mathf.Lerp(r0, r1, b), 20,
                    i % 2 == 0 ? C("f4f0ea") : C("d83a30"), false);
            }
            mb.Cylinder(new Vector3(0, -0.1f, 0), 0.5f, r0 + 0.3f, r0 + 0.25f, 20, C("8a8478"));
            mb.Cylinder(new Vector3(0, height, 0), 0.15f, r1 + 0.45f, r1 + 0.45f, 20, C("2a2e34"));
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                mb.Box(new Vector3(Mathf.Cos(a) * (r1 + 0.4f), height + 0.45f, Mathf.Sin(a) * (r1 + 0.4f)), new Vector3(0.04f, 0.6f, 0.04f),
                    C("2a2e34"));
            }
            mb.Torus(new Vector3(0, height + 0.75f, 0), r1 + 0.4f, 0.03f, 24, 4, C("2a2e34"));
            mb.Cylinder(new Vector3(0, height + 0.15f, 0), 1.3f, r1 * 0.75f, r1 * 0.75f, 16, lit ? G("fff0b0") : C("c8e4ec"));
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                mb.Box(new Vector3(Mathf.Cos(a) * r1 * 0.76f, height + 0.8f, Mathf.Sin(a) * r1 * 0.76f), new Vector3(0.05f, 1.3f, 0.05f),
                    C("2a2e34"));
            }
            mb.Cone(new Vector3(0, height + 1.45f, 0), 0.9f, r1 * 0.95f, 16, C("d83a30"));
            mb.Sphere(new Vector3(0, height + 2.4f, 0), 0.12f, C("2a2e34"), 5, 7);
            // door + two little windows
            mb.Box(new Vector3(0, 1.0f, r0 - 0.02f), new Vector3(0.8f, 2.0f, 0.1f), C("3a2a20"));
            mb.Box(new Vector3(0, height * 0.45f, Mathf.Lerp(r0, r1, 0.45f) - 0.01f), new Vector3(0.45f, 0.7f, 0.08f), C("2a3450"));
            mb.Box(new Vector3(0, height * 0.75f, Mathf.Lerp(r0, r1, 0.75f) - 0.01f), new Vector3(0.4f, 0.6f, 0.08f), C("2a3450"));
            return mb;
        }
    }
}

namespace TF
{
    /// <summary>Spins its transform around the world up axis (lighthouse beam, fans).</summary>
    public class Spin : MonoBehaviour
    {
        public float speed = 30f;
        void Update() => transform.Rotate(Vector3.up, speed * Time.deltaTime, Space.World);
    }
}

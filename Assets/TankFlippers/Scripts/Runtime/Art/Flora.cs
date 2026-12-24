using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Small natural things that grow on tank backdrops and tank floors: leaves, blades, ferns, moss cushions, stones,
    /// branches, corals. Leafy parts carry their looseness in the vertex alpha (1 = rooted, 0 = the tip) for the toon
    /// shader's sway, so they belong into a mesh drawn with <see cref="Leafy"/>; everything else goes into a solid mesh.</summary>
    public static class Flora
    {
        public static Color32 C(string h) => Mats.C32(h);
        public static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, Mathf.Clamp01(t));
        public static Color32 Shade(Color32 c, float k) =>
            new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);
        /// <summary>The colour with a looseness of 0 (rooted) to 1 (free).</summary>
        public static Color32 Loose(Color32 c, float w) { c.a = (byte)(255 - Mathf.Clamp01(w) * 255f); return c; }
        public static float R(System.Random r) => (float)r.NextDouble();
        public static float R(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        public static Color32 Pick(System.Random r, params Color32[] c) => c[r.Next(c.Length)];

        static readonly Dictionary<int, Material> leafy = new Dictionary<int, Material>();

        /// <summary>Swaying, and drawn after the ink outline (but before the water): a thousand blades of grass with a
        /// black line round each would be a black patch. `amp` = metres at the tips, `q` = how big the plants are.</summary>
        public static Material Leafy(float amp, float q)
        {
            int key = Mathf.RoundToInt(amp * 5000f) * 1000 + Mathf.RoundToInt(q * 100f);
            if (leafy.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Mats.Toon(Color.white, null, false, 0f, 0f, "leafy")) { name = "Leafy" + key, renderQueue = 2900 };
            m.SetFloat("_Sway", amp);
            m.SetFloat("_SwayFreq", 9f / Mathf.Max(0.2f, q));
            m.SetFloat("_GlowStrength", 0f);
            Mats.Lamplit(m, 1.05f);
            leafy[key] = m;
            return m;
        }

        // ------------------------------------------------------------------ leaves
        /// <summary>A quad seen from both sides with the same normals (a leaf is lit the same from behind).</summary>
        static void Both(MB mb, int a, int b, int c, int d) { mb.Quad(a, b, c, d); mb.Quad(a, d, c, b); }

        /// <summary>A leaf: three points across (the midrib sunk into a soft fold), widest below the middle, bending down by
        /// `droop`. `light` = where its good side looks (the shading leans that way too, so a bush reads as one soft shape).</summary>
        public static void Leaf(MB mb, Vector3 root, Vector3 dir, Vector3 light, float len, float wid, float droop, Color32 c0, Color32 c1,
            float sway, int seg = 4, float fold = 0.22f, float sway0 = 0f)
        {
            dir.Normalize();
            var side = Vector3.Cross(light, dir);
            if (side.sqrMagnitude < 1e-5f) side = Vector3.Cross(Vector3.right, dir);
            side.Normalize();
            int st = mb.VertCount;
            var p = root;
            var d = dir;
            for (int i = 0; i <= seg; i++)
            {
                float t = (float)i / seg;
                float w = wid * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.06f, 1f, t), 0.75f));
                if (i == seg) w = 0.0004f;
                var n = Vector3.Cross(d, side).normalized;
                var nn = (n * 0.75f + light.normalized * 0.45f).normalized;
                var col = Loose(Mix(c0, c1, t), sway0 + sway * t * t);
                var rib = Loose(Shade(Mix(c0, c1, t), 1.16f), sway0 + sway * t * t);
                mb.Vert(p - side * w, (nn - side * 0.3f).normalized, Vector2.zero, col);
                mb.Vert(p - n * (w * fold * 2f), nn, Vector2.zero, rib);
                mb.Vert(p + side * w, (nn + side * 0.3f).normalized, Vector2.zero, col);
                p += d * (len / seg);
                d = (d + Vector3.down * (droop * 2f / seg)).normalized;
            }
            for (int i = 0; i < seg; i++)
            {
                int a = st + i * 3;
                Both(mb, a, a + 3, a + 4, a + 1);
                Both(mb, a + 1, a + 4, a + 5, a + 2);
            }
        }

        /// <summary>A blade of grass: flat, tapering, leaning over by `bend` (a horizontal vector, metres at the tip).</summary>
        public static void Blade(MB mb, Vector3 root, Vector3 up, Vector3 across, float len, float wid, Vector3 bend, Color32 c0,
            Color32 c1, float sway, int seg = 3)
        {
            int st = mb.VertCount;
            across.Normalize();
            var n = Vector3.Cross(up, across).normalized;
            if (n.y < 0) n = -n;
            var nn = (n * 0.4f + Vector3.up * 0.8f).normalized;
            for (int i = 0; i <= seg; i++)
            {
                float t = (float)i / seg, w = wid * 0.5f * (1f - t * t * 0.96f);
                var p = root + up * (len * (t - 0.12f * t * t)) + bend * (t * t);
                var c = Loose(Mix(c0, c1, t), sway * t * t);
                mb.Vert(p - across * w, nn, Vector2.zero, c);
                mb.Vert(p + across * w, nn, Vector2.zero, c);
            }
            for (int i = 0; i < seg; i++) { int a = st + i * 2; Both(mb, a, a + 2, a + 3, a + 1); }
        }

        /// <summary>A tuft of blades fanning out from one point.</summary>
        public static void Tuft(MB mb, System.Random r, Vector3 root, Vector3 up, int n, float len, float wid, float spread, Color32 c0,
            Color32 c1, float sway, Vector3 lean = default)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (i + R(r)) / n * Mathf.PI * 2f, l = len * R(r, 0.65f, 1.1f);
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var b = o * (l * spread * R(r, 0.5f, 1.2f)) + lean * l;
                Blade(mb, root + o * (wid * R(r, 0.2f, 1.4f)), up, Vector3.Cross(Vector3.up, o) + o * R(r, -0.6f, 0.6f), l,
                    wid * R(r, 0.8f, 1.15f), b, c0, Shade(c1, R(r, 0.86f, 1.12f)), sway);
            }
        }

        /// <summary>A plant whose leaves all start at one point: `rise` 1 = straight along `n`, 0 = flat out.</summary>
        public static void Rosette(MB mb, System.Random r, Vector3 root, Vector3 n, int leaves, float len, float wid, float rise,
            float droop, Color32 c0, Color32 c1, float sway, int seg = 4)
        {
            n.Normalize();
            var t = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var b = Vector3.Cross(n, t);
            float ph = R(r) * 6.28f;
            for (int i = 0; i < leaves; i++)
            {
                float a = ph + (i + R(r, -0.25f, 0.25f)) / leaves * Mathf.PI * 2f, k = R(r, 0.72f, 1.1f);
                var o = t * Mathf.Cos(a) + b * Mathf.Sin(a);
                var d = Vector3.Slerp(o, n, Mathf.Clamp01(rise + R(r, -0.12f, 0.12f)));
                float sh = R(r, 0.84f, 1.12f);
                Leaf(mb, root + o * (wid * 0.12f), d, n + Vector3.up * 0.4f, len * k, wid * k, droop, Shade(c0, sh), Shade(c1, sh), sway,
                    seg);
            }
        }

        /// <summary>A fern frond: an arching rib with pairs of leaflets that get shorter towards the tip.</summary>
        public static void Frond(MB mb, Vector3 root, Vector3 dir, Vector3 light, float len, float wid, float droop, Color32 c0, Color32 c1,
            float sway, int pairs = 7)
        {
            dir.Normalize();
            var side = Vector3.Cross(light, dir).normalized;
            var p = root;
            var d = dir;
            float step = len / pairs;
            for (int i = 0; i < pairs; i++)
            {
                float t = (float)i / pairs, t1 = (i + 1f) / pairs;
                var p1 = p + d * step;
                var n = Vector3.Cross(d, side).normalized;
                var nn = (n * 0.6f + light.normalized * 0.6f).normalized;
                var ca = Loose(Mix(c0, c1, t), sway * t * t);
                var cb = Loose(Mix(c0, c1, t1), sway * t1 * t1);
                // the rib
                float rw = len * 0.012f;
                int q = mb.VertCount;
                mb.Vert(p - side * rw, nn, Vector2.zero, ca);
                mb.Vert(p + side * rw, nn, Vector2.zero, ca);
                mb.Vert(p1 + side * rw, nn, Vector2.zero, cb);
                mb.Vert(p1 - side * rw, nn, Vector2.zero, cb);
                Both(mb, q, q + 3, q + 2, q + 1);
                // the pair: two leaning diamonds
                float w = wid * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.22f, 0.97f, t));
                for (int s = -1; s <= 1; s += 2)
                {
                    var tip = p + side * (s * w) + d * (step * 0.9f) - n * (w * 0.25f);
                    var mid = Vector3.Lerp(p, tip, 0.45f);
                    q = mb.VertCount;
                    var ct = Loose(Shade(cb, 1.08f), sway * t1 * t1);
                    mb.Vert(p, nn, Vector2.zero, ca);
                    mb.Vert(mid + d * (step * 0.42f), nn, Vector2.zero, cb);
                    mb.Vert(tip, nn, Vector2.zero, ct);
                    mb.Vert(mid - d * (step * 0.32f), nn, Vector2.zero, ca);
                    Both(mb, q, q + 1, q + 2, q + 3);
                }
                p = p1;
                d = (d + Vector3.down * (droop * 2f / pairs)).normalized;
            }
        }

        public static void Fern(MB mb, System.Random r, Vector3 root, Vector3 n, int fronds, float len, Color32 c0, Color32 c1, float sway)
        {
            n.Normalize();
            var t = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var b = Vector3.Cross(n, t);
            float ph = R(r) * 6.28f;
            for (int i = 0; i < fronds; i++)
            {
                float a = ph + (i + R(r, -0.2f, 0.2f)) / fronds * Mathf.PI * 2f;
                var o = t * Mathf.Cos(a) + b * Mathf.Sin(a);
                float l = len * R(r, 0.75f, 1.1f);
                Frond(mb, root, Vector3.Slerp(o, n, 0.5f), n + Vector3.up * 0.5f, l, l * 0.42f, 0.55f, c0, Shade(c1, R(r, 0.9f, 1.1f)),
                    sway, 6);
            }
        }

        // ------------------------------------------------------------------ moss, stones
        /// <summary>A soft cushion (half a lumpy ball) sitting on a surface with normal `n`; light on top, dark at the hem.</summary>
        public static void Cushion(MB mb, System.Random r, Vector3 at, Vector3 n, float rad, float h, Color32 top, Color32 hem, int lon = 8)
        {
            n.Normalize();
            var t = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var b = Vector3.Cross(n, t);
            int st = mb.VertCount;
            float ph = R(r) * 6.28f;
            mb.Vert(at + n * h, n, Vector2.zero, top);
            for (int ring = 1; ring <= 3; ring++)
            {
                float a = ring * 0.5236f, y = Mathf.Cos(a) * h, x = Mathf.Sin(a) * rad;
                if (ring == 3) y = -h * 0.25f;
                for (int k = 0; k < lon; k++)
                {
                    float w = ph + k * Mathf.PI * 2f / lon, j = 1f + (ring == 1 ? 0.1f : 0.16f) * Mathf.Sin(k * 2.4f + ph * 3f + ring);
                    var o = t * Mathf.Cos(w) + b * Mathf.Sin(w);
                    mb.Vert(at + o * (x * j) + n * y, (o * Mathf.Sin(a) + n * (Mathf.Cos(a) + 0.35f)).normalized, Vector2.zero,
                        Mix(top, hem, (ring - 0.5f) / 2.5f));
                }
            }
            // (t, b, n) is left- or right-handed depending on n: look at the first triangle
            var v1 = t * Mathf.Cos(ph) + b * Mathf.Sin(ph);
            var v2 = t * Mathf.Cos(ph + 0.5f) + b * Mathf.Sin(ph + 0.5f);
            bool flip = Vector3.Dot(Vector3.Cross(v1, v2), n) < 0;
            void T(int a, int c, int d)
            {
                if (flip) mb.Tri(a, d, c); else mb.Tri(a, c, d);
            }
            for (int k = 0; k < lon; k++)
            {
                int k1 = (k + 1) % lon;
                T(st, st + 1 + k, st + 1 + k1);
                for (int ring = 0; ring < 2; ring++)
                {
                    int a = st + 1 + ring * lon + k, c = st + 1 + ring * lon + k1, a2 = a + lon, c2 = c + lon;
                    T(a, a2, c2);
                    T(a, c2, c);
                }
            }
        }

        /// <summary>A boulder with flat faces: lit on top, dark below, each face a shade of its own.</summary>
        public static void Rock(MB mb, System.Random r, Vector3 c, Vector3 rad, float yaw, Color32 top, Color32 low, int lon = 7,
            float jitter = 0.24f, float mossy = 0f, Color32 moss = default)
        {
            const int lat = 4;
            var q = Quaternion.Euler(R(r, -14f, 14f), yaw, R(r, -14f, 14f));
            var p = new Vector3[lat + 1, lon];
            for (int j = 0; j <= lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    float a = Mathf.PI * (j / (float)lat - 0.5f), w = (i + (j & 1) * 0.5f) * Mathf.PI * 2f / lon;
                    float k = j == 0 || j == lat ? 1f : 1f - jitter * R(r);
                    p[j, i] = c
                        + q * new Vector3(Mathf.Cos(a) * Mathf.Cos(w) * rad.x * k, Mathf.Sin(a) * rad.y * (j == lat ? 0.88f : 1f),
                            Mathf.Cos(a) * Mathf.Sin(w) * rad.z * k);
                }
            void F(Vector3 a, Vector3 b, Vector3 d)
            {
                var n = Vector3.Cross(b - a, d - a);
                if (n.sqrMagnitude < 1e-14f) return;
                n.Normalize();
                if (Vector3.Dot(n, (a + b + d) / 3f - c) < 0)
                {
                    var e = b;
                    b = d;
                    d = e;
                    n = -n;
                }
                var col = Shade(Mix(low, top, n.y * 0.5f + 0.55f), R(r, 0.9f, 1.08f));
                if (mossy > 0 && n.y > 0.45f && R(r) < mossy) col = Shade(moss, R(r, 0.85f, 1.1f));
                int x = mb.Vert(a, n, Vector2.zero, col), y = mb.Vert(b, n, Vector2.zero, col), z = mb.Vert(d, n, Vector2.zero, col);
                mb.Tri(x, y, z);
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int i1 = (i + 1) % lon;
                    var a = p[j, i];
                    var b = p[j, i1];
                    var d = p[j + 1, i1];
                    var e = p[j + 1, i];
                    if (j > 0) F(a, b, (j & 1) == 0 ? e : d);
                    if (j < lat - 1) F((j & 1) == 0 ? b : a, d, e);
                }
        }

        /// <summary>A hewn block: a box with nudged corners, flat faces, the upper face light and the lower one dark. The back (-z)
        /// is left open. `rot` turns it, +z = towards the viewer.</summary>
        public static void Block(MB mb, System.Random r, Vector3 c, Vector3 size, Quaternion rot, Color32 col, float jitter,
            float topK = 1.16f, float lowK = 0.62f)
        {
            var h = size * 0.5f;
            var v = new Vector3[8];
            float jx = Mathf.Min(size.x, size.y) * jitter;
            for (int i = 0; i < 8; i++)
            {
                var o = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                if ((i & 4) != 0) o += new Vector3(R(r, -jx, jx), R(r, -jx, jx) * 0.6f, R(r, -jx, 0f));
                v[i] = c + rot * o;
            }
            void Q(int a, int b, int d, int e, float k)
            {
                var n = Vector3.Cross(v[b] - v[a], v[e] - v[a]).normalized;
                var cc = Shade(col, k);
                int x = mb.Vert(v[a], n, Vector2.zero, cc), y = mb.Vert(v[b], n, Vector2.zero, cc), z = mb.Vert(v[d], n, Vector2.zero, cc),
                    w = mb.Vert(v[e], n, Vector2.zero, cc);
                mb.Quad(x, y, z, w);
            }
            Q(5, 7, 6, 4, 1f);          // front (+z)
            Q(2, 6, 7, 3, topK);        // top
            Q(0, 1, 5, 4, lowK);        // underneath
            Q(1, 3, 7, 5, 0.86f);       // +x
            Q(0, 4, 6, 2, 0.8f);        // -x
        }

        // ------------------------------------------------------------------ wood
        /// <summary>A bent tube through the points, tapering from r0 to r1, its colour running from c0 to c1.</summary>
        public static void Limb(MB mb, List<Vector3> pts, float r0, float r1, Color32 c0, Color32 c1, int seg = 6, float knobbly = 0f,
            System.Random r = null)
        {
            var rad = new float[pts.Count];
            var col = new Color32[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                float t = i / (float)(pts.Count - 1);
                rad[i] = Mathf.Lerp(r0, r1, t) * (r != null && knobbly > 0 ? 1f + R(r, -knobbly, knobbly) : 1f);
                col[i] = Mix(c0, c1, t);
            }
            mb.Tube(pts, rad, seg, c0, true, col);
        }

        public static void Mushroom(MB mb, Vector3 at, Vector3 n, float h, Color32 stem, Color32 cap, Color32 dots, System.Random r)
        {
            mb.Push(at, Quaternion.FromToRotation(Vector3.up, n.normalized));
            mb.Cylinder(Vector3.zero, h * 0.7f, h * 0.16f, h * 0.11f, 7, stem, false);
            mb.Sphere(new Vector3(0, h * 0.68f, 0), new Vector3(h * 0.42f, h * 0.32f, h * 0.42f), 6, 10, cap);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.257f + R(r), e = R(r, 0.35f, 1.1f);
                mb.Sphere(new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * h * 0.41f, h * 0.68f + Mathf.Sin(e) * h * 0.31f,
                    Mathf.Sin(a) * Mathf.Cos(e) * h * 0.41f), h * 0.055f, dots, 4, 6);
            }
            mb.Pop();
        }

        /// <summary>A little star of petals (daisies, bromeliads from above, anubias flowers).</summary>
        public static void Flower(MB leaf, Vector3 at, Vector3 n, float rad, int petals, Color32 petal, Color32 heart, float loose)
        {
            n.Normalize();
            var t = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var b = Vector3.Cross(n, t);
            var pc = Loose(petal, loose);
            var hc = Loose(heart, loose);
            for (int i = 0; i < petals; i++)
            {
                float a = i * Mathf.PI * 2f / petals, w = Mathf.PI / petals * 0.86f;
                Vector3 O(float x) => t * Mathf.Cos(x) + b * Mathf.Sin(x);
                int q = leaf.VertCount;
                leaf.Vert(at, n, Vector2.zero, Loose(Shade(petal, 0.85f), loose));
                leaf.Vert(at + O(a - w) * (rad * 0.72f) + n * (rad * 0.1f), n, Vector2.zero, pc);
                leaf.Vert(at + O(a) * rad + n * (rad * 0.18f), n, Vector2.zero, pc);
                leaf.Vert(at + O(a + w) * (rad * 0.72f) + n * (rad * 0.1f), n, Vector2.zero, pc);
                Both(leaf, q, q + 1, q + 2, q + 3);
            }
            int c = leaf.VertCount;
            leaf.Vert(at + n * (rad * 0.26f), n, Vector2.zero, Loose(Shade(heart, 1.1f), loose));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                leaf.Vert(at + (t * Mathf.Cos(a) + b * Mathf.Sin(a)) * (rad * 0.27f) + n * (rad * 0.1f), n, Vector2.zero, hc);
            }
            for (int i = 0; i < 6; i++)
            {
                leaf.Tri(c, c + 1 + i, c + 1 + (i + 1) % 6);
                leaf.Tri(c, c + 1 + (i + 1) % 6, c + 1 + i);
            }
        }

        // ------------------------------------------------------------------ corals and shells
        /// <summary>Finger coral: forking stubs with pale tips.</summary>
        public static void Staghorn(MB mb, System.Random r, Vector3 at, Vector3 dir, float len, float rad, Color32 c, Color32 tip,
            int forks)
        {
            var d = (dir.normalized + new Vector3(R(r, -0.25f, 0.25f), R(r, 0f, 0.3f), R(r, -0.25f, 0.25f))).normalized;
            var e = at + d * len;
            Limb(mb, new List<Vector3> { at, (at + e) * 0.5f + new Vector3(R(r, -1f, 1f), R(r, -1f, 1f), R(r, -1f, 1f)) * (len * 0.08f),
                e }, rad, rad * 0.7f, c, forks > 0 ? c
                    : tip, 6);
            mb.Sphere(e, rad * (forks > 0 ? 0.72f : 0.85f), forks > 0 ? c : tip, 5, 6);
            if (forks <= 0) return;
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.094f + R(r);
                var s = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var b = Vector3.Cross(d, s);
                Staghorn(mb, r, Vector3.Lerp(at, e, R(r, 0.55f, 0.98f)), d * 0.75f + (s * Mathf.Cos(a) + b * Mathf.Sin(a)) * 0.75f,
                    len * R(r, 0.6f, 0.85f), rad * 0.78f, c, tip, forks - 1);
            }
        }

        /// <summary>Brain coral: a dome with raised, winding ridges.</summary>
        public static void Brain(MB mb, System.Random r, Vector3 at, Vector3 n, float rad, Color32 c, Color32 groove)
        {
            const int la = 7, lo = 16;
            var q = Quaternion.FromToRotation(Vector3.up, n.normalized);
            int st = mb.VertCount;
            float ph = R(r) * 6f;
            for (int j = 0; j <= la; j++)
                for (int i = 0; i <= lo; i++)
                {
                    float a = j / (float)la * 1.7f, w = i * Mathf.PI * 2f / lo;
                    float g = j == 0 ? 0.5f : 0.5f + 0.5f * Mathf.Sin(w * 5f + 2.2f * Mathf.Sin(a * 4f + ph));
                    var d = q * new Vector3(Mathf.Sin(a) * Mathf.Cos(w), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(w));
                    mb.Vert(at + d * (rad * (0.9f + 0.1f * g)), d, Vector2.zero, Mix(groove, c, g * 1.5f - 0.2f));
                }
            for (int j = 0; j < la; j++) for (int i = 0; i < lo; i++)
            {
                int a = st + j * (lo + 1) + i, b = a + lo + 1;
                mb.Quad(a, a + 1, b + 1, b);
            }
        }

        /// <summary>A bunch of tube sponges with dark mouths.</summary>
        public static void Tubes(MB mb, System.Random r, Vector3 at, Vector3 dir, int n, float len, float rad, Color32 c, Color32 rim)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + R(r), k = R(r, 0.55f, 1f);
                var d = (dir.normalized + new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a)) * R(r, 0.15f, 0.42f)).normalized;
                var b = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (rad * 1.1f);
                var e = b + d * (len * k);
                var cc = Shade(c, R(r, 0.88f, 1.08f));
                mb.Tube(new List<Vector3> { b, Vector3.Lerp(b, e, 0.6f), e }, new[] { rad * 0.62f, rad * 0.95f, rad }, 8, cc, false,
                    new[] { Shade(cc, 0.7f), cc, rim });
                mb.Disc(e - d * (rad * 0.1f), rad * 0.94f, 8, d, Shade(c, 0.28f));
            }
        }

        /// <summary>A sea fan: a flat net of twigs, spread across `right`, swaying a little (leafy mesh).</summary>
        public static void Fan(MB leaf, System.Random r, Vector3 at, Vector3 up, Vector3 right, float size, Color32 c, float sway)
        {
            var n = Vector3.Cross(right, up).normalized;
            if (n.z < 0) n = -n;
            void Twig(Vector3 p, float ang, float l, float w, int depth, float k)
            {
                var d = up * Mathf.Cos(ang) + right * Mathf.Sin(ang);
                var s = Vector3.Cross(n, d).normalized;
                var e = p + d * l;
                float k1 = Mathf.Min(1f, k + l / size);
                int q = leaf.VertCount;
                var a = Loose(Shade(c, 0.8f + 0.3f * k), sway * k * k);
                var b = Loose(Shade(c, 0.8f + 0.3f * k1), sway * k1 * k1);
                leaf.Vert(p - s * w, n, Vector2.zero, a);
                leaf.Vert(p + s * w, n, Vector2.zero, a);
                leaf.Vert(e + s * (w * 0.75f), n, Vector2.zero, b);
                leaf.Vert(e - s * (w * 0.75f), n, Vector2.zero, b);
                Both(leaf, q, q + 1, q + 2, q + 3);
                if (depth <= 0) return;
                Twig(e, ang * 0.92f - R(r, 0.22f, 0.44f), l * R(r, 0.72f, 0.9f), w * 0.8f, depth - 1, k1);
                Twig(e, ang * 0.92f + R(r, 0.22f, 0.44f), l * R(r, 0.72f, 0.9f), w * 0.8f, depth - 1, k1);
                if (depth > 2) Twig(Vector3.Lerp(p, e, 0.6f), ang + (R(r) < 0.5f ? -0.8f : 0.8f), l * 0.6f, w * 0.7f, depth - 2, k1);
            }
            Twig(at, 0f, size * 0.24f, size * 0.026f, 5, 0f);
        }

        /// <summary>An anemone: a fat foot (solid) and a crown of soft tentacles (leafy).</summary>
        public static void Anemone(MB solid, MB leaf, System.Random r, Vector3 at, Vector3 n, float rad, Color32 foot, Color32 arm,
            Color32 tip, float sway)
        {
            Cushion(solid, r, at, n, rad * 0.62f, rad * 0.5f, foot, Shade(foot, 0.7f));
            n.Normalize();
            var t = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var b = Vector3.Cross(n, t);
            int k = 16;
            for (int i = 0; i < k; i++)
            {
                float a = i * 2.399f, e = Mathf.Sqrt((i + 0.5f) / k);
                var o = t * Mathf.Cos(a) + b * Mathf.Sin(a);
                var d = (n * (1.15f - e * 0.75f) + o * (e * 0.9f)).normalized;
                Leaf(leaf, at + n * (rad * 0.4f) + o * (rad * 0.5f * e), d, n + o * 0.3f, rad * R(r, 0.8f, 1.05f), rad * 0.24f, 0.15f, arm,
                    tip, sway, 3, 0.1f);
            }
        }

        public static void Starfish(MB mb, Vector3 at, Vector3 n, float rad, Color32 c, float turn = 0f)
        {
            n.Normalize();
            var t = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var b = Vector3.Cross(n, t);
            int m = mb.Vert(at + n * (rad * 0.3f), n, Vector2.zero, Shade(c, 1.12f));
            int st = mb.VertCount;
            for (int i = 0; i < 10; i++)
            {
                float a = turn + i * Mathf.PI / 5f, k = (i & 1) == 0 ? 1f : 0.42f;
                var o = t * Mathf.Cos(a) + b * Mathf.Sin(a);
                mb.Vert(at + o * (rad * k) + n * (rad * 0.05f), (n + o * 0.5f).normalized, Vector2.zero, (i & 1) == 0 ? c
                    : Shade(c, 0.82f));
            }
            bool flip = Vector3.Dot(Vector3.Cross(t, b), n) < 0;
            for (int i = 0; i < 10; i++)
            {
                int i1 = (i + 1) % 10;
                if (flip) mb.Tri(m, st + i1, st + i); else mb.Tri(m, st + i, st + i1);
            }
        }

        /// <summary>A spiral snail shell lying on its side. `dir` = towards the pointed end.</summary>
        public static void SnailShell(MB mb, Vector3 at, Vector3 dir, float len, Color32 a, Color32 b)
        {
            dir.Normalize();
            var pts = new List<Vector3>();
            var rad = new List<float>();
            var col = new List<Color32>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                pts.Add(at + dir * (len * (t - 0.4f)));
                rad.Add(len * 0.36f * Mathf.Pow(1f - t, 0.8f) * ((i & 1) == 0 ? 0.82f : 1.04f) + 0.0003f);
                col.Add((i & 1) == 0 ? b : a);
            }
            mb.Tube(pts, rad, 7, a, true, col);
        }

        /// <summary>A scallop shell lying flat: ribs fanning out from the hinge.</summary>
        public static void Scallop(MB mb, Vector3 at, Vector3 n, Vector3 dir, float size, Color32 a, Color32 b)
        {
            n.Normalize();
            dir = Vector3.ProjectOnPlane(dir, n).normalized;
            var s = Vector3.Cross(n, dir);
            const int k = 10;
            int st = mb.VertCount;
            mb.Vert(at - dir * (size * 0.5f), n, Vector2.zero, b);
            for (int ring = 1; ring <= 2; ring++)
                for (int i = 0; i <= k; i++)
                {
                    float w = (i / (float)k - 0.5f) * 2.5f, l = size * (ring == 1 ? 0.55f : 1f) * (0.86f + 0.14f * Mathf.Cos(w));
                    bool rib = (i & 1) == 0;
                    mb.Vert(at - dir * (size * 0.5f) + (dir * Mathf.Cos(w) + s * Mathf.Sin(w)) * l
                        + n * (size * ((ring == 1 ? 0.26f : 0.06f) + (rib ? 0.05f : 0f))),
                        (n + (dir * Mathf.Cos(w) + s * Mathf.Sin(w)) * 0.35f).normalized, Vector2.zero, rib ? a
                            : b);
                }
            void T(int x, int y, int z) { mb.Tri(x, y, z); mb.Tri(x, z, y); }
            for (int i = 0; i < k; i++)
            {
                T(st, st + 1 + i, st + 2 + i);
                T(st + 1 + i, st + 1 + i + k + 1, st + 2 + i + k + 1);
                T(st + 1 + i, st + 2 + i + k + 1, st + 2 + i);
            }
        }
    }
}

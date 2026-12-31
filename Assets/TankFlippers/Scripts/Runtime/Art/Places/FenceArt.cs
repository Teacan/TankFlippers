using UnityEngine;

namespace TF
{
    /// <summary>What a piece of land is closed off with. A fence is made of panels between two points on the ground; the caller lays each
    /// panel along the slope (posts stay upright, rails follow the ground), so a run has no gaps and no steps.</summary>
    public static class FenceArt
    {
        public enum Kind { Picket, Boards, Rails, Bars, Hedge, Wall, Bamboo }

        public struct Style
        {
            public Kind kind;
            public float height;
            /// <summary>Boards or leaves; posts, pillars or coping.</summary>
            public Color32 main, trim;

            public Style(Kind k, float h, Color32 a, Color32 b)
            {
                kind = k;
                height = h;
                main = a;
                trim = b;
            }

            /// <summary>How thick it is (its collider too).</summary>
            public float Thick => kind == Kind.Hedge ? 0.55f : kind == Kind.Wall ? 0.24f : kind == Kind.Bars ? 0.22f : 0.12f;
            /// <summary>Metres from one post to the next (panels are cut there).</summary>
            public float Bay => kind == Kind.Hedge ? 3.2f : kind == Kind.Bars ? 3.6f : kind == Kind.Wall ? 4f : 2.2f;
        }

        /// <summary>How far it goes down into the ground (which is never quite straight between two posts).</summary>
        const float Deep = 0.28f;

        static Color32 S(Color32 c, float k) => Mats.Shade(c, k);

        static float Rnd(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x8da6b343u ^ (uint)b * 0xd8163841u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return (h & 0xffff) / 65536f;
            }
        }

        /// <summary>One panel, `len` long: x along it (0 .. len), y up from the ground, z across (+z = the side it shows). `no` = a number
        /// that differs from panel to panel (shades). Leaves go into `leaf` (HouseArt.HedgeMat), all else into `mb`.</summary>
        public static void Panel(MB mb, MB leaf, Style s, float len, int no)
        {
            switch (s.kind)
            {
                case Kind.Picket: Picket(mb, s, len, no); break;
                case Kind.Boards: Boards(mb, s, len, no); break;
                case Kind.Rails: Rails(mb, s, len, no); break;
                case Kind.Bars: Bars(mb, s, len); break;
                case Kind.Wall: Wall(mb, s, len, no); break;
                case Kind.Bamboo: Bamboo(mb, s, len, no); break;
                default:
                    float h = s.height * (0.97f + 0.06f * Rnd(no, 3));
                    var r = new System.Random(no);
                    leaf.Add(HouseArt.Hedge(len + 0.05f, h + 0.1f, s.Thick, r, s.main), new Vector3(len * 0.5f, -0.1f, 0), 0);
                    break;
            }
        }

        /// <summary>The post at the end of a panel; `gate` = the stronger one beside an opening.</summary>
        public static void Post(MB mb, Style s, bool gate)
        {
            float h = s.height;
            switch (s.kind)
            {
                case Kind.Hedge:
                    if (!gate) return;
                    goto case Kind.Picket;
                case Kind.Rails:
                case Kind.Picket:
                case Kind.Boards:
                    float w = gate ? 0.16f : 0.1f, t = h + (gate ? 0.14f : 0.03f);
                    mb.Box(new Vector3(0, (t - Deep) * 0.5f, 0), new Vector3(w, t + Deep, w), S(s.trim, 0.9f));
                    if (gate) mb.Box(new Vector3(0, t + 0.02f, 0), new Vector3(w + 0.06f, 0.05f, w + 0.06f), s.trim);
                    if (gate) mb.Sphere(new Vector3(0, t + 0.1f, 0), new Vector3(0.075f, 0.075f, 0.075f), s.trim, 5, 8);
                    break;
                case Kind.Bars:
                case Kind.Wall:
                    if (s.kind == Kind.Wall && !gate) return;
                    float p = gate ? 0.42f : 0.32f, top = h + (gate ? 0.22f : 0.1f);
                    mb.Box(new Vector3(0, (top - Deep) * 0.5f, 0), new Vector3(p, top + Deep, p), s.trim);
                    mb.Box(new Vector3(0, top + 0.03f, 0), new Vector3(p + 0.12f, 0.08f, p + 0.12f), S(s.trim, 1.08f));
                    if (gate) mb.Sphere(new Vector3(0, top + 0.2f, 0), new Vector3(0.14f, 0.14f, 0.14f), S(s.trim, 1.08f), 6, 10);
                    break;
                case Kind.Bamboo:
                    mb.Cylinder(new Vector3(0, -Deep, 0), h + Deep + (gate ? 0.2f : 0.06f), gate ? 0.085f : 0.06f, gate ? 0.08f : 0.055f, 8,
                        S(s.main, 0.86f));
                    break;
            }
        }

        /// <summary>A board standing on edge: front, back and top (nobody sees the rest).</summary>
        static void Board(MB mb, float x0, float x1, float y0, float y1, float z, float d, Color32 c)
        {
            mb.QuadFace(new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), new Vector3(x0, y0, z), c);
            mb.QuadFace(new Vector3(x0, y0, z - d), new Vector3(x0, y1, z - d), new Vector3(x1, y1, z - d), new Vector3(x1, y0, z - d), c);
            mb.QuadFace(new Vector3(x0, y1, z - d), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y1, z - d), c);
        }

        static void Picket(MB mb, Style s, float len, int no)
        {
            foreach (var y in new[] { 0.26f, s.height - 0.24f })
                mb.Box(new Vector3(len * 0.5f, y, -0.012f), new Vector3(len, 0.075f, 0.03f), S(s.main, 0.9f));
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.185f));
            float d = len / n, w = d * 0.62f, z = 0.022f, zb = 0.003f, tip = s.height, neck = s.height - w * 0.55f, y0 = 0.05f;
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) * d, a = x - w * 0.5f, b = x + w * 0.5f;
                var c = S(s.main, 0.97f + 0.05f * Rnd(no, i));
                Vector3 V(float px, float py, float pz) => new Vector3(px, py, pz);
                // the front and the back with their points, the narrow sides and the two slopes on top
                mb.QuadFace(V(b, y0, z), V(b, neck, z), V(a, neck, z), V(a, y0, z), c);
                mb.QuadFace(V(a, y0, zb), V(a, neck, zb), V(b, neck, zb), V(b, y0, zb), c);
                foreach (bool front in new[] { true, false })
                {
                    float q = front ? z : zb;
                    var nrm = front ? Vector3.forward : Vector3.back;
                    int k = mb.Vert(V(a, neck, q), nrm, Vector2.zero, c);
                    mb.Vert(V(x, tip, q), nrm, Vector2.zero, c);
                    mb.Vert(V(b, neck, q), nrm, Vector2.zero, c);
                    if (front) mb.Tri(k, k + 2, k + 1); else mb.Tri(k, k + 1, k + 2);
                }
                var e = S(c, 0.86f);
                mb.QuadFace(V(a, y0, z), V(a, neck, z), V(a, neck, zb), V(a, y0, zb), e);
                mb.QuadFace(V(b, y0, zb), V(b, neck, zb), V(b, neck, z), V(b, y0, z), e);
                mb.QuadFace(V(a, neck, zb), V(a, neck, z), V(x, tip, z), V(x, tip, zb), c);
                mb.QuadFace(V(x, tip, zb), V(x, tip, z), V(b, neck, z), V(b, neck, zb), c);
            }
        }

        /// <summary>A garden gate, `len` wide, its hinges at x = 0: made like the fence it belongs to (a hedge and a wall get a wooden
        /// one).</summary>
        public static void Gate(MB mb, Style s, float len, int no)
        {
            float h = Mathf.Clamp(s.height, 0.85f, 1.3f);
            if (s.kind == Kind.Bars)
            {
                foreach (var y in new[] { 0.12f, h - 0.12f })
                    mb.Box(new Vector3(len * 0.5f, y, 0), new Vector3(len, 0.045f, 0.04f), s.main);
                int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.15f));
                for (int i = 0; i <= n; i++)
                    Bar(mb, len * i / n, 0.07f, h - 0.06f + 0.16f * Mathf.Sin(Mathf.PI * i / n),
                        i == 0 || i == n ? 0.022f : 0.013f, s.main);
                return;
            }
            var wood = s.kind == Kind.Hedge || s.kind == Kind.Wall ? new Color32(0xf6, 0xf2, 0xea, 255) : s.main;
            float d = 0.032f, yb = 0.24f, yt = h - 0.24f;
            foreach (var y in new[] { yb, yt }) mb.Box(new Vector3(len * 0.5f, y, -d), new Vector3(len, 0.08f, 0.035f), S(wood, 0.88f));
            // the brace that keeps it from sagging
            var run = new Vector3(len - 0.1f, yt - yb, 0);
            mb.Push(new Vector3(len * 0.5f, (yb + yt) * 0.5f, -d), Quaternion.Euler(0, 0, Mathf.Atan2(run.y, run.x) * Mathf.Rad2Deg));
            mb.Box(Vector3.zero, new Vector3(run.magnitude, 0.07f, 0.03f), S(wood, 0.84f));
            mb.Pop();
            if (s.kind == Kind.Bamboo) { Bamboo(mb, new Style(s.kind, h, s.main, s.trim), len, no); return; }
            Picket(mb, new Style(Kind.Picket, h, wood, wood), len, no);
        }

        static void Boards(MB mb, Style s, float len, int no)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.2f));
            float d = len / n;
            for (int i = 0; i < n; i++)
                Board(mb, i * d + 0.004f, (i + 1) * d - 0.004f, -Deep, s.height + (Rnd(no, i) - 0.5f) * 0.03f, i % 2 == 0 ? 0.03f : 0.018f,
                    0.03f, S(s.main, 0.88f + 0.2f * Rnd(i, no + 7)));
            foreach (var y in new[] { 0.35f, s.height - 0.3f })
                mb.Box(new Vector3(len * 0.5f, y, -0.03f), new Vector3(len, 0.09f, 0.04f), S(s.trim, 0.86f));
            mb.Box(new Vector3(len * 0.5f, s.height + 0.02f, 0.01f), new Vector3(len, 0.035f, 0.1f), s.trim);
        }

        static void Rails(MB mb, Style s, float len, int no)
        {
            int n = s.height > 1.15f ? 3 : 2;
            for (int i = 0; i < n; i++)
                mb.Box(new Vector3(len * 0.5f, Mathf.Lerp(0.38f, s.height - 0.14f, i / (n - 1f)), 0.05f),
                    new Vector3(len + 0.02f, 0.13f, 0.045f), S(s.main, 0.92f + 0.14f * Rnd(no, i)));
        }

        static void Bars(MB mb, Style s, float len)
        {
            const float Foot = 0.34f;
            mb.Box(new Vector3(len * 0.5f, (Foot - Deep) * 0.5f, 0), new Vector3(len, Foot + Deep, 0.2f), S(s.trim, 0.94f));
            mb.Box(new Vector3(len * 0.5f, Foot + 0.02f, 0), new Vector3(len, 0.05f, 0.26f), S(s.trim, 1.06f));
            foreach (var y in new[] { Foot + 0.16f, s.height - 0.16f })
                mb.Box(new Vector3(len * 0.5f, y, 0), new Vector3(len, 0.04f, 0.035f), s.main);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.17f));
            for (int i = 1; i < n; i++)
            {
                float x = len * i / n, h = s.height + (i % 2 == 0 ? 0.05f : -0.04f);
                Bar(mb, x, Foot + 0.03f, h, 0.013f, s.main);
            }
        }

        /// <summary>A thin upright bar with a point.</summary>
        static void Bar(MB mb, float x, float y0, float y1, float r, Color32 c)
        {
            Vector3 a = new Vector3(x - r, y0, -r), b = new Vector3(x + r, y0, -r),
                d = new Vector3(x + r, y0, r), e = new Vector3(x - r, y0, r),
                up = new Vector3(0, y1 - y0, 0);
            mb.QuadFace(a, a + up, b + up, b, c);
            mb.QuadFace(b, b + up, d + up, d, c);
            mb.QuadFace(d, d + up, e + up, e, c);
            mb.QuadFace(e, e + up, a + up, a, c);
            mb.QuadFace(a + up, e + up, d + up, b + up, c);
        }

        static void Wall(MB mb, Style s, float len, int no)
        {
            // courses of blocks, each a shade of its own, under a coping
            const float Row = 0.27f, Block = 0.62f, T = 0.11f;
            int rows = Mathf.Max(1, Mathf.RoundToInt(s.height / Row));
            float rh = s.height / rows;
            for (int r = -1; r < rows; r++)
            {
                float y0 = r < 0 ? -Deep : r * rh, y1 = (r + 1) * rh, shift = (r & 1) == 0 ? 0 : Block * 0.5f;
                for (float x = -shift; x < len - 0.01f; x += Block)
                {
                    float a = Mathf.Max(0, x), b = Mathf.Min(len, x + Block);
                    if (b - a < 0.02f) continue;
                    var c = S(s.main, 0.86f + 0.2f * Rnd(no * 31 + r, (int)(x * 5f)));
                    mb.QuadFace(new Vector3(b, y0, T), new Vector3(b, y1, T), new Vector3(a, y1, T), new Vector3(a, y0, T), c);
                    mb.QuadFace(new Vector3(a, y0, -T), new Vector3(a, y1, -T), new Vector3(b, y1, -T), new Vector3(b, y0, -T), c);
                }
            }
            foreach (float x in new[] { 0f, len })
            {
                // (the ends, seen beside an opening)
                Vector3 a = new Vector3(x, -Deep, -T), b = new Vector3(x, -Deep, T), up = new Vector3(0, s.height + Deep, 0);
                if (x > 0) mb.QuadFace(a, a + up, b + up, b, S(s.main, 0.9f)); else mb.QuadFace(b, b + up, a + up, a, S(s.main, 0.9f));
            }
            mb.Box(new Vector3(len * 0.5f, s.height + 0.035f, 0), new Vector3(len + 0.02f, 0.08f, T * 2f + 0.1f), s.trim);
        }

        static void Bamboo(MB mb, Style s, float len, int no)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.105f));
            for (int i = 0; i < n; i++)
                mb.Cylinder(new Vector3((i + 0.5f) * len / n, -0.1f, 0), s.height + 0.1f + (Rnd(no, i) - 0.5f) * 0.07f, 0.05f, 0.047f, 6,
                    S(s.main, 0.86f + 0.2f * Rnd(i, no + 5)), true);
            for (int k = 0; k < 3; k++)
                mb.Box(new Vector3(len * 0.5f, Mathf.Lerp(0.3f, s.height - 0.25f, k / 2f), 0.055f), new Vector3(len, 0.05f, 0.03f), s.trim);
        }
    }
}

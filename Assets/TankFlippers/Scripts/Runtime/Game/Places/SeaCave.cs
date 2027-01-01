using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace TF
{
    /// <summary>The Sea Life inside the mountain: a gate in the rock face, a hall, a passage with windows into the rock, the dark cave of
    /// the jellyfish, a dome of kelp, the grotto with the giant tank, a tunnel of glass through the shark tank, and back to the hall.
    /// Everything stands on one plan (metres, origin = the gate, +z into the mountain) and is cut out of one block of rock
    /// (<see cref="Cavern"/>). This file: the plan and the rock. SeaCaveArt: the tools; SeaCaveRooms: what stands where.</summary>
    public sealed partial class SeaCave
    {
        public static SeaCave I { get; private set; }

        public readonly Transform root;
        public readonly CaveLife life;
        readonly Cavern cave;
        Way gallery, linkA, linkB, tunnel;
        float tunnelIn, tunnelOut;
        readonly List<Win> wins = new List<Win>();

        // where the rooms are
        static readonly Vector3 HallAt = new Vector3(0, 0, 26f), DeepAt = new Vector3(-44f, 0, 71f), DomeAt = new Vector3(-26f, 0, 92f),
            GrottoAt = new Vector3(3f, 0, 58.4f), SharkAt = new Vector3(40f, 0, 49f), FrontAt = new Vector3(0, 0, -6f);
        const float DeepYaw = -90f, DeepGlass = 6.6f, GrottoGlass = 10.4f, Glass = 5.35f; // (the last: from the middle of the gallery)
        /// <summary>The tunnel of glass: half its width, where its vault begins, the middle of its ribs along the way.</summary>
        const float VaultR = 2.25f, Sill = 0.75f;
        float[] ribs;
        /// <summary>Behind this line the light is the cave's, before it the day's.</summary>
        const float Threshold = 2.2f;

        /// <summary>A way through the rock: its middle line, and a map of how far everything is from it.</summary>
        sealed class Way
        {
            const float X0 = -76f, Z0 = -10f, Step = 0.5f, Far = 9f;
            const int Nx = 280, Nz = 240;
            readonly Vector3[] p;
            readonly float[] at;
            readonly float[] dist = new float[Nx * Nz], along = new float[Nx * Nz];
            public readonly float half, high;
            public float Length => at[at.Length - 1];

            public Way(float half, float high, params Vector2[] pts)
            {
                this.half = half;
                this.high = high;
                var l = new List<Vector3>();
                Vector3 K(int i) => i < 0 ? 2f * K(0) - K(1) : i >= pts.Length ? 2f * K(pts.Length - 1) - K(pts.Length - 2)
                    : new Vector3(pts[i].x, 0, pts[i].y);
                for (int i = 0; i + 1 < pts.Length; i++)
                    for (int k = 0; k < 12; k++) l.Add(Spline(K(i - 1), K(i), K(i + 1), K(i + 2), k / 12f));
                l.Add(K(pts.Length - 1));
                p = l.ToArray();
                at = new float[p.Length];
                for (int i = 1; i < p.Length; i++) at[i] = at[i - 1] + (p[i] - p[i - 1]).magnitude;
                Parallel.For(0, Nz, k =>
                {
                    for (int i = 0; i < Nx; i++)
                    {
                        var q = new Vector3(X0 + i * Step, 0, Z0 + k * Step);
                        float best = Far * Far, s = 0;
                        for (int n = 0; n + 1 < p.Length; n++)
                        {
                            var d = p[n + 1] - p[n];
                            float t = Mathf.Clamp01(Vector3.Dot(q - p[n], d) / d.sqrMagnitude), m = (q - p[n] - d * t).sqrMagnitude;
                            if (m >= best) continue;
                            best = m;
                            s = at[n] + d.magnitude * t;
                        }
                        dist[k * Nx + i] = Mathf.Sqrt(best);
                        along[k * Nx + i] = s;
                    }
                });
            }

            static Vector3 Spline(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
                0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

            float Read(float[] map, Vector3 q, float none)
            {
                float x = (q.x - X0) / Step, z = (q.z - Z0) / Step;
                int i = (int)x, k = (int)z;
                if (x < 0 || z < 0 || i >= Nx - 1 || k >= Nz - 1) return none;
                x -= i;
                z -= k;
                int n = k * Nx + i;
                return (map[n] * (1f - x) + map[n + 1] * x) * (1f - z) + (map[n + Nx] * (1f - x) + map[n + Nx + 1] * x) * z;
            }

            /// <summary>How far a point is from the middle line (never more than 9 m).</summary>
            public float Dist(Vector3 q) => Read(dist, q, Far);
            /// <summary>How far along the way it is.</summary>
            public float Along(Vector3 q) => Read(along, q, 0);

            public Vector3 P(float s)
            {
                int i = Seg(s);
                return Vector3.LerpUnclamped(p[i], p[i + 1], (s - at[i]) / (at[i + 1] - at[i]));
            }

            public Vector3 T(float s) => (P(s + 0.6f) - P(s - 0.6f)).normalized;
            /// <summary>To the right of the way.</summary>
            public Vector3 Side(float s)
            {
                var t = T(s);
                return new Vector3(t.z, 0, -t.x);
            }

            int Seg(float s)
            {
                int i = 0;
                while (i + 2 < p.Length && at[i + 1] < s) i++;
                return i;
            }

            /// <summary>The bore: a flat floor, walls, a rounded roof.</summary>
            public float Bore(Vector3 q)
            {
                float round = half * 0.55f, a = Dist(q) - half + round, b = Mathf.Abs(q.y - high * 0.47f) - high * 0.53f + round;
                float m = Mathf.Max(a, 0), n = Mathf.Max(b, 0);
                return Mathf.Sqrt(m * m + n * n) + Mathf.Min(Mathf.Max(a, b), 0) - round;
            }
        }

        /// <summary>A window into the rock and the tank behind it. Its own frame: the glass is at z = 0, +z goes into the tank.</summary>
        sealed class Win
        {
            public Vector3 at;
            public float yaw, cy;
            public Quaternion q, back;
            /// <summary>Less than 0 = glass (u across, v up from the middle of the window).</summary>
            public System.Func<float, float, float> open;
            public Vector3 tankC, tankHalf;
            public Vector2 size;
            /// <summary>set: how much deeper in the rock it sits than usual.</summary>
            public float lip = 0.3f, lipZ = -0.75f, deep = 1f, set;
            public string name;
            public int look;

            public Win Turn(float y)
            {
                yaw = y;
                q = Quaternion.Euler(0, y, 0);
                back = Quaternion.Inverse(q);
                return this;
            }

            public Vector3 In(Vector3 p) => back * (p - at);
        }

        static float Blob(float u, float v, float k, params (float u, float v, float r)[] c)
        {
            float d = 99f;
            foreach (var o in c) d = Cavern.Join(d, Mathf.Sqrt((u - o.u) * (u - o.u) + (v - o.v) * (v - o.v)) - o.r, k);
            return d;
        }

        static float Smooth(float a, float b, float x)
        {
            x = Mathf.Clamp01((x - a) / (b - a));
            return x * x * (3f - 2f * x);
        }

        // ------------------------------------------------------------------ the plan
        void Plan()
        {
            Vector2 V(float x, float z) => new Vector2(x, z);
            gallery = new Way(4.5f, 5.8f, V(-6f, 26f), V(-16f, 25.2f), V(-28f, 24.6f), V(-39.5f, 31f), V(-45.6f, 44.5f), V(-46.4f, 57.4f));
            linkA = new Way(3.0f, 4.7f, V(-45.7f, 81f), V(-45.4f, 88f), V(-40f, 92.4f), V(-32f, 92.6f));
            linkB = new Way(3.0f, 4.7f, V(-25f, 86f), V(-23.4f, 77f), V(-22.4f, 69.5f), V(-18f, 63f), V(-9f, 59f));
            tunnel = new Way(VaultR, 3f, V(17f, 57f), V(29f, 59.6f), V(39.5f, 54.5f), V(41.5f, 42f), V(35f, 29.5f), V(24f, 24.4f),
                V(8f, 26f));

            // the stretch under glass
            bool was = false;
            for (float s = 0; s < tunnel.Length; s += 0.1f)
            {
                bool wet = SharkBox(tunnel.P(s) + Vector3.up * 3f) < 0;
                if (wet && !was) tunnelIn = s;
                if (!wet && was) tunnelOut = s;
                was = wet;
            }
            float gap = (tunnelOut - tunnelIn) / 4f;
            ribs = new[] { tunnelIn, tunnelIn + gap, tunnelIn + gap * 2, tunnelIn + gap * 3, tunnelOut };

            // three kinds of windows, on both sides of the gallery
            var forms = new (System.Func<float, float, float> open, float cy, Vector2 size, Vector3 c, Vector3 half)[]
            {
                ((u, v) => Blob(u, v, 0.9f, (-0.9f, 0.1f, 1.4f), (0.85f, 0.5f, 1.25f), (0.2f, -0.4f, 1.2f)), 1.95f, new Vector2(5.4f, 4.4f),
                    new Vector3(0, 3.0f, 2.65f), new Vector3(2.9f, 2.7f, 2.3f)),
                ((u, v) => Blob(u, v, 1.1f, (-1.9f, -0.15f, 1.5f), (0f, 0.3f, 1.95f), (1.9f, -0.1f, 1.5f)), 2.15f, new Vector2(8.8f, 4.6f),
                    new Vector3(0, 3.1f, 3.05f), new Vector3(4.8f, 2.85f, 2.7f)),
                ((u, v) => Blob(u, v, 0.9f, (-1.1f, 0.2f, 1.45f), (1.0f, -0.1f, 1.6f)), 2.0f, new Vector2(5.8f, 4.4f),
                    new Vector3(0, 3.0f, 2.65f), new Vector3(3.0f, 2.7f, 2.3f)),
            };
            foreach (var (s, side, form, name) in new (float, float, int, string)[]
            {
                (12.5f, 1f, 0, "CLOWNFISH CORNER"), (16f, -1f, 1, "RAY LAGOON"), (23.5f, 1f, 1, "CORAL WALL"),
                    (28f, -1f, 2, "SEAHORSE GARDEN"),
                (35f, -1f, 0, "LION'S DEN"), (38f, 1f, 2, "NEON NOOK"), (44.5f, -1f, 1, "ANGEL ARCH"), (50.5f, 1f, 1, "TURTLE REEF"),
                    (54f, -1f, 0, "MORAY HOLES"),
            })
            {
                var f = forms[form];
                var n = gallery.Side(s) * side;
                // (on the inside of a bend the ends of a straight tank would stand out into the passage: it goes deeper into the rock
                // there)
                float away = Glass;
                var along = new Vector3(n.z, 0, -n.x) * (f.half.x + 0.4f);
                while (away < Glass + 2f && Mathf.Min(gallery.Dist(gallery.P(s) + n * (away - 0.3f) + along),
                    gallery.Dist(gallery.P(s) + n * (away - 0.3f) - along)) < 4.9f) away += 0.05f;
                wins.Add(new Win { at = gallery.P(s) + n * away, cy = f.cy, open = f.open, size = f.size, tankC = f.c, tankHalf = f.half,
                    name = name, look = wins.Count, set = away - Glass, lipZ = -0.75f - away + Glass }
                    .Turn(Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg));
            }
            // the three tall ones of the jellyfish
            var turn = Quaternion.Euler(0, DeepYaw, 0);
            foreach (var (x, y, w, h) in new[] { (-7.0f, 2.95f, 1.8f, 2.45f), (-1.2f, 3.45f, 2.3f, 3.0f), (4.8f, 2.9f, 1.8f, 2.4f) })
                wins.Add(new Win { at = DeepAt + turn * new Vector3(x, 0, DeepGlass), cy = y,
                    size = new Vector2(w * 2 + 1.4f, h * 2 + 1.4f), look = 100 + wins.Count - 9,
                    open = (u, v) => (Mathf.Sqrt(u * u / (w * w) + v * v / (h * h)) - 1f) * w, tankC = new Vector3(0, y + 0.2f, 2.1f),
                    tankHalf = new Vector3(w + 0.5f, h + 0.7f, 1.8f), lip = 0.28f, lipZ = -0.6f, deep = 0.9f }.Turn(DeepYaw));
        }

        // ------------------------------------------------------------------ the rock
        static float SharkBox(Vector3 p) => Cavern.Box(p, SharkAt + Vector3.up * 5.5f, new Vector3(12.5f, 7f, 16.5f), 3f);
        static Vector3 DeepIn(Vector3 p) => new Vector3(p.z - DeepAt.z, p.y, DeepAt.x - p.x);
        /// <summary>Where the lake of the dark cave ends (in its own frame; the lake lies in front of it).</summary>
        static float Shore(float x) => -0.6f + Mathf.Sin(x * 0.35f) * 0.9f;
        static float Portal(Vector3 p) => p.y < 3.2f ? Mathf.Abs(p.x) - 3.5f : Mathf.Sqrt(p.x * p.x + (p.y - 3.2f) * (p.y - 3.2f)) - 3.5f;

        float Vault(Vector3 p)
        {
            float d = tunnel.Dist(p), y = p.y - Sill;
            return y < 0 ? d - VaultR : Mathf.Sqrt(d * d + y * y) - VaultR;
        }

        static float GrottoOpen(Vector3 g) => Mathf.Max(Blob(g.x, g.y - 5.2f, 2.4f, (-9.4f, -0.7f, 4.0f), (-3.8f, 0.3f, 4.9f),
            (2.6f, 0.5f, 5.1f), (8.6f, -0.5f, 4.2f)),
            0.5f - g.y);

        float Shape(Vector3 p)
        {
            Vector3 g = p - GrottoAt, d = DeepIn(p), k = p - DomeAt;
            float f = Cavern.Ell(p, HallAt + Vector3.up * 2f, new Vector3(11f, 5.2f, 7.8f));
            f = Cavern.Join(f, Mathf.Max(Portal(p), Mathf.Abs(p.z - 10f) - 11f), 0.8f);
            f = Cavern.Join(f, gallery.Bore(p), 1.2f);
            f = Cavern.Join(f, linkA.Bore(p), 1.2f);
            f = Cavern.Join(f, linkB.Bore(p), 1.2f);
            f = Cavern.Join(f, Cavern.Box(d, new Vector3(0, 3.9f, -1f), new Vector3(13f, 4.7f, 7f), 3f), 1.5f);
            // the dome, and the hole the daylight comes in by
            f = Cavern.Join(f, Cavern.Ell(k, new Vector3(0, 5f, 0), new Vector3(9.4f, 11f, 9.4f)), 1.2f);
            f = Cavern.Join(f, Cavern.Stick(k, new Vector3(0, 13f, 0), new Vector3(0.4f, 30f, 0.5f), 3.3f, 3.6f), 1.2f);
            // the grotto, open towards the giant tank, with a hole in its roof
            f = Cavern.Join(f, Mathf.Max(Cavern.Ell(g, new Vector3(0, 4f, 0), new Vector3(21f, 9.4f, 14.5f)), g.z - GrottoGlass + 1.0f),
                1.2f);
            f = Cavern.Join(f, Cavern.Stick(g, new Vector3(-9.8f, 10.5f, -5.4f), new Vector3(-11.8f, 30f, -6.4f), 2.1f, 2.7f), 1.5f);
            // floors; the bed of the lake
            float dip = Mathf.Abs(d.x) < 16f && d.z < 3f && d.z > -10f ? Smooth(0, 1, (Shore(d.x) - d.z) / 1.6f) * 1.1f : 0f;
            f = Cavern.Fill(f, p.y + dip, 0.45f);
            // steps to sit on at the back of the grotto; the pool under its waterfall
            for (int i = 0; i < 3; i++)
                f = Cavern.Fill(f, Cavern.Box(g, new Vector3(5f, 0, -8f - i * 1.5f), new Vector3(9f - i, 0.5f + i * 0.5f, 1.6f), 0.12f),
                    0.1f);
            f = Cavern.Join(f, Cavern.Ell(g, new Vector3(-12.2f, 0.1f, -5.4f), new Vector3(3.6f, 1.1f, 3.0f)), 0.5f);
            // the round tank of the kelp: a plinth, a collar of rock under the roof, open to the sky
            float r = Mathf.Sqrt(k.x * k.x + k.z * k.z);
            if (r < 12f)
            {
                f = Cavern.Fill(f, Mathf.Max(r - 4.75f, k.y - 0.95f), 0.25f);
                f = Cavern.Fill(f, Mathf.Max(Mathf.Abs(r - 4.75f) - 0.65f, 12.2f + 0.5f * Mathf.Sin(Mathf.Atan2(k.z, k.x) * 5f) - k.y),
                    0.5f);
            }
            // the tanks behind the windows
            foreach (var w in wins)
            {
                if ((p - w.at).sqrMagnitude > 160f) continue;
                f = Mathf.Min(f, Cavern.Box(w.In(p), w.tankC, w.tankHalf, 1f));
            }
            // the giant: a rock with an arch in it, a second one
            if (g.z > GrottoGlass - 3f)
            {
                f = Mathf.Min(f, Cavern.Box(g, new Vector3(0, 5.6f, 18.6f), new Vector3(18f, 7.2f, 7.4f), 3f));
                f = Cavern.Fill(f, Mathf.Max(Cavern.Ell(g, new Vector3(-7f, -0.6f, 18f), new Vector3(5.5f, 4.6f, 2.4f)),
                    -Cavern.Stick(g, new Vector3(-6.4f, 0.2f, 12f), new Vector3(-6.4f, 0.2f, 24f), 2.1f, 2.1f)), 0.6f);
                f = Cavern.Fill(f, Cavern.Ell(g, new Vector3(9f, -0.8f, 20f), new Vector3(4f, 4f, 3f)), 0.8f);
            }
            // the sharks', and the tunnel through it on a bank of rock, between ribs
            float v = Vault(p), box = SharkBox(p);
            if (box < 8f)
            {
                float t = Cavern.Fill(box, Mathf.Max(tunnel.Dist(p) - VaultR - 0.95f, p.y - Sill - 0.15f), 0.9f), s = tunnel.Along(p);
                for (int i = 0; i < ribs.Length; i++)
                {
                    bool end = i == 0 || i == ribs.Length - 1;
                    t = Cavern.Fill(t, Mathf.Max(v - (end ? 2.8f : 0.7f), Mathf.Abs(s - ribs[i]) - (end ? 1.7f : 0.36f)), 0.5f);
                }
                foreach (var (c, e) in Reefs) t = Cavern.Fill(t, Cavern.Ell(p, c, e), 1f);
                f = Mathf.Min(f, Cavern.Fill(t, p.y, 0.3f));
            }
            return Cavern.Join(f, Mathf.Max(v + 0.02f, -p.y), 0.12f);
        }

        /// <summary>Rocks on the bed of the shark tank.</summary>
        static readonly (Vector3 c, Vector3 r)[] Reefs = { (new Vector3(32.5f, 0, 49f), new Vector3(3.6f, 4.2f, 4.2f)),
            (new Vector3(49.5f, 0, 58f), new Vector3(3.2f, 5.6f, 3.6f)),
            (new Vector3(48.8f, 0, 41f), new Vector3(3f, 3.8f, 4f)), (new Vector3(31f, 0, 38f), new Vector3(2.4f, 3.4f, 2.6f)),
                (new Vector3(35.5f, 0, 63.5f), new Vector3(3.2f, 3.4f, 2f)) };

        // dripstones, sorted into squares of two metres
        struct Drip { public Vector3 a, b; public float r0, r1, k; }
        const int Dn = 80;
        readonly List<Drip>[] drips = new List<Drip>[Dn * Dn];

        static int DripCell(float x, float z)
        {
            int i = Mathf.FloorToInt((x + 80f) / 2f), k = Mathf.FloorToInt((z + 20f) / 2f);
            return i < 0 || k < 0 || i >= Dn || k >= Dn ? -1 : k * Dn + i;
        }

        void AddDrip(Vector3 a, Vector3 b, float r0, float k = 0.55f, float r1 = 0.045f)
        {
            if (Shape(a) < 0.25f) return; // (nothing there to hang from: a passage that runs on into a high room)
            float far = Mathf.Max(r0, r1) + k + 0.5f;
            for (float x = a.x - far; x < a.x + far + 2f; x += 2f)
                for (float z = a.z - far; z < a.z + far + 2f; z += 2f)
                {
                    int c = DripCell(Mathf.Min(x, a.x + far), Mathf.Min(z, a.z + far));
                    if (c < 0) continue;
                    var l = drips[c];
                    if (l == null) drips[c] = l = new List<Drip>();
                    if (l.Count == 0 || l[l.Count - 1].a != a) l.Add(new Drip { a = a, b = b, r0 = r0, r1 = r1, k = k });
                }
        }

        void Drips()
        {
            var r = new System.Random(3);
            // (the roof of the gallery is at 5.8 m, lower at the walls)
            for (int i = 0; i < 150; i++)
            {
                float s = Rn(r, 4f, gallery.Length - 1f), x = Rn(r, -3.9f, 3.9f), l = Rn(r, 0.4f, 1.7f)
                    * (Mathf.Abs(x) > 2.2f ? 1f : 0.65f);
                var p = gallery.P(s) + gallery.Side(s) * x;
                AddDrip(new Vector3(p.x, 8.4f, p.z), new Vector3(p.x, 5.5f - l, p.z), Rn(r, 0.36f, 0.75f), 0.5f);
            }
            for (int i = 0; i < 60; i++)
            {
                float s = Rn(r, 6f, gallery.Length - 2f), x = i % 2 == 0 ? -4.0f : 4.0f;
                var p = gallery.P(s) + gallery.Side(s) * x;
                bool glass = false;
                foreach (var w in wins)
                {
                    var q = w.In(p);
                    glass |= Mathf.Abs(q.x) < w.size.x * 0.5f + 0.7f && Mathf.Abs(q.z) < 4f;
                }
                if (glass) continue;
                AddDrip(new Vector3(p.x, -0.6f, p.z), new Vector3(p.x, Rn(r, 0.5f, 1.5f), p.z), Rn(r, 0.3f, 0.55f), 0.5f);
            }
            foreach (var w in new[] { linkA, linkB })
                for (int i = 0; i < 34; i++)
                {
                    float s = Rn(r, 0f, w.Length), x = Rn(r, -2.6f, 2.6f);
                    var p = w.P(s) + w.Side(s) * x;
                    AddDrip(new Vector3(p.x, 6.2f, p.z), new Vector3(p.x, 4.5f - Rn(r, 0.3f, 1.2f) * (Mathf.Abs(x) > 1.4f ? 1f : 0.6f),
                        p.z), Rn(r, 0.25f, 0.5f), 0.45f);
                }
            void Under(Vector3 c, Vector3 rad, int n, float l0, float l1, System.Func<Vector3, float, bool> free)
            {
                for (int i = 0; i < n; i++)
                {
                    float x = Rn(r, -1f, 1f) * rad.x * 0.92f, z = Rn(r, -1f, 1f) * rad.z * 0.92f, u = 1f - x * x / (rad.x * rad.x) - z
                        * z / (rad.z * rad.z), l = Rn(r, l0, l1);
                    if (u < 0.06f) continue;
                    float top = rad.y * Mathf.Sqrt(u);
                    if (!free(new Vector3(x, c.y + top, z), l)) continue;
                    AddDrip(c + new Vector3(x, top + 3.6f, z), c + new Vector3(x, top - l, z), Rn(r, 0.5f, 1.15f), 0.8f, 0.06f);
                }
            }
            Under(HallAt + Vector3.up * 2f, new Vector3(11f, 5.2f, 7.8f), 46, 0.5f, 1.9f, (p, l) => p.y - l > 3.6f
                && Mathf.Abs(p.x) > 1.5f);
            Under(GrottoAt + Vector3.up * 4f, new Vector3(21f, 9.4f, 14.5f), 90, 1.2f, 3.8f, (p, l) => p.y > 7f
                && !(p.z > 6f && Mathf.Abs(p.x) < 13f && p.y - l < 11f)
                && new Vector2(p.x + 10.4f, p.z + 5.7f).magnitude > 4.4f && p.z < 9.2f);
            Under(DomeAt + Vector3.up * 5f, new Vector3(9.4f, 11f, 9.4f), 60, 0.8f, 2.6f, (p, l) => new Vector2(p.x, p.z).magnitude > 6.1f
                && p.y > 6f);
            var turn = Quaternion.Euler(0, DeepYaw, 0);
            for (int i = 0; i < 66; i++)
            {
                var p = DeepAt + turn * new Vector3(Rn(r, -12.4f, 12.4f), 0, Rn(r, -7f, 5.6f));
                AddDrip(new Vector3(p.x, 11.6f, p.z), new Vector3(p.x, 8.2f - Rn(r, 0.6f, 2.9f), p.z), Rn(r, 0.42f, 0.9f), 0.7f);
            }
        }

        float Late(Vector3 p, float f)
        {
            int c = DripCell(p.x, p.z);
            if (c >= 0 && drips[c] != null)
                foreach (var d in drips[c])
                    if (p.y > Mathf.Min(d.a.y, d.b.y) - 1.2f) f = Cavern.Fill(f, Cavern.Stick(p, d.a, d.b, d.r0, d.r1), d.k);
            foreach (var w in wins)
            {
                if ((p - w.at).sqrMagnitude > 90f) continue;
                var q = w.In(p);
                if (Mathf.Abs(q.z) > 3f + w.set) continue;
                float o = w.open(q.x, q.y - w.cy);
                // the wall between the visitors and the water: no boulder may break through it
                float wall = Mathf.Max(Mathf.Abs(q.x) - w.tankHalf.x - 0.6f, Mathf.Abs(q.z - 0.02f) - 0.26f),
                    room = w.look < 100 ? 4.6f - gallery.Dist(p) : -1f;
                f = Cavern.Fill(f, Mathf.Max(Mathf.Max(wall, room), Mathf.Abs(q.y - w.cy) - w.tankHalf.y - 0.6f), 0.4f);
                // a lip of rock round every window
                f = Cavern.Fill(f, Mathf.Max(Mathf.Abs(o - w.lip) - w.lip + 0.03f, Mathf.Abs(q.z - w.lipZ) - 0.5f), 0.35f);
                f = Cavern.Join(f, Mathf.Max(o, Mathf.Max(q.z, -q.z - w.set) - 1.7f), 0.2f);
            }
            var g = p - GrottoAt;
            if (g.z < GrottoGlass - 5f || g.z > GrottoGlass + 4f || Mathf.Abs(g.x) > 22f) return f;
            float e = GrottoOpen(g);
            f = Cavern.Fill(f, Mathf.Max(Mathf.Abs(g.z - GrottoGlass + 0.1f) - 0.7f, Mathf.Max(Mathf.Abs(g.x) - 19.5f, g.y - 14f)), 0.4f);
            f = Cavern.Fill(f, Mathf.Max(Mathf.Abs(e - 0.45f) - 0.42f, Mathf.Abs(g.z - GrottoGlass + 1.0f) - 0.85f), 0.6f);
            f = Cavern.Join(f, Mathf.Max(e, Mathf.Abs(g.z - GrottoGlass) - 2.6f), 0.4f);
            // one pillar left standing in front of the glass
            float wide = 0.6f + 0.045f * (g.y - 4.9f) * (g.y - 4.9f), dx = g.x - 6.1f - Mathf.Sin(g.y * 0.5f) * 0.25f, dz = g.z
                - GrottoGlass + 0.6f;
            return Cavern.Fill(f, Mathf.Sqrt(dx * dx + dz * dz) - wide + 0.18f * Mathf.Sin(g.y * 2.3f + g.x), 0.7f);
        }

        bool Busy(Vector3 p, float far)
        {
            foreach (var w in wins)
            {
                var q = w.In(p);
                if (Mathf.Abs(q.x) < w.size.x * 0.5f + far && Mathf.Abs(q.z) < 2.2f + far && Mathf.Abs(q.y - w.cy) < w.size.y * 0.5f
                    + far) return true;
            }
            var g = p - GrottoAt;
            if (Mathf.Abs(g.x) < 17f + far && Mathf.Abs(g.z - GrottoGlass) < 3f + far && g.y < 13f + far) return true;
            for (float x = -far; x <= far; x += 1.5f)
                for (float z = -far; z <= far; z += 1.5f)
                {
                    int c = DripCell(p.x + x, p.z + z);
                    if (c < 0 || drips[c] == null) continue;
                    foreach (var d in drips[c]) if (p.y + far > Mathf.Min(d.a.y, d.b.y) && p.y - far < Mathf.Max(d.a.y, d.b.y)) return true;
                }
            return false;
        }

        /// <summary>The bed and the walls of a tank.</summary>
        bool Wet(Vector3 p)
        {
            var g = p - GrottoAt;
            if (g.z > GrottoGlass + 0.7f && g.z < 28f && Mathf.Abs(g.x) < 20f) return true;
            float x = p.x - DomeAt.x, z = p.z - DomeAt.z;
            if (p.y > 0.8f && p.y < 13f && x * x + z * z < 4.25f * 4.25f) return true;
            if (SharkBox(p) < 1.1f && Vault(p) > 0.12f)
            {
                float s = tunnel.Along(p);
                if (s > tunnelIn - 0.4f && s < tunnelOut + 0.4f || tunnel.Dist(p) > 6f) return true;
            }
            foreach (var w in wins)
            {
                if ((p - w.at).sqrMagnitude > 90f) continue;
                var q = w.In(p);
                if (q.z > 0.42f && Mathf.Abs(q.x) < w.tankHalf.x + 1.1f && q.z < w.tankC.z + w.tankHalf.z + 1.1f) return true;
            }
            return false;
        }

        float Rough(Vector3 p)
        {
            var g = p - GrottoAt;
            if (g.z > GrottoGlass - 0.5f && g.z < GrottoGlass + 0.4f && GrottoOpen(g) < 0.4f) return 0.3f;
            float gate = Mathf.Min(Mathf.Abs(tunnel.Along(p) - tunnelIn), Mathf.Abs(tunnel.Along(p) - tunnelOut));
            if (gate < 3f && tunnel.Dist(p) < 6.5f && p.x > 14f) return p.y < 0.3f ? 0f : 0.3f;
            foreach (var w in wins)
            {
                if ((p - w.at).sqrMagnitude > 60f) continue;
                var q = w.In(p);
                if (Mathf.Max(q.z, -q.z - w.set) < 1.3f && Mathf.Abs(q.x) < w.tankHalf.x + 1f && Mathf.Abs(q.y - w.cy) < w.tankHalf.y
                    + 1f) return 0.4f;
            }
            if (Wet(p)) return 1f;
            if (p.z < 17f) return p.y < 0.5f ? 0f : 0.2f;
            if (tunnel.Dist(p) < 5f && p.x > 14f)
            {
                float v = Vault(p);
                return v < -0.35f || p.y < 0.3f ? 0f : Mathf.Clamp01((v + 0.35f) / 0.7f)
                    * (tunnel.Along(p) < tunnelIn - 1.5f || tunnel.Along(p) > tunnelOut + 1.5f ? 0.8f : 0.5f);
            }
            float up = Mathf.Clamp01((p.y - 0.55f) / 0.9f);
            return g.z < -5f && g.x > -5f && g.x < 15f && g.z > -15f ? up * 0.55f : up;
        }

        // colours, once and for all (the rock is painted on every core)
        static readonly Color GalA = Mats.Hex("756a60"), GalB = Mats.Hex("a8937a"), GalLow = Mats.Hex("4d5450"), GroA = Mats.Hex("6c645c"),
            GroB = Mats.Hex("9c8c78"),
            GroLow = Mats.Hex("4c5254"), DeepA = Mats.Hex("5c587a"), DeepB = Mats.Hex("857ea2"), DeepLow = Mats.Hex("4a4e70"),
                TunA = Mats.Hex("80776e"), TunB = Mats.Hex("a89a88"),
            TunLow = Mats.Hex("66696a"), WetA = Mats.Hex("6f7f96"), WetB = Mats.Hex("9aa6b4"), Sand = Mats.Hex("e8d8ac"),
                WetLow = Mats.Hex("6a7a8a"), BigA = Mats.Hex("4f6c8c"),
            BigB = Mats.Hex("7e9ab4"), BigSand = Mats.Hex("d8d0b0"), BigLow = Mats.Hex("4c6880"), ShaA = Mats.Hex("4e5a66"),
                ShaB = Mats.Hex("84888a"), ShaSand = Mats.Hex("e6cf96"),
            ShaLow = Mats.Hex("587690"), Moss = Mats.Hex("6f8f4a"), DomA = Mats.Hex("5f6a5c"), DomB = Mats.Hex("94987c"),
                DomLow = Mats.Hex("46554a");

        /// <summary>Layers of grey and brown rock, dark in the cracks, damp and a little green near the floor.</summary>
        static Color32 Strata(Vector3 p, Vector3 n, float open, float rnd, Color a, Color b, Color low, float moss)
        {
            float t = Cavern.Noise(new Vector3(p.x * 0.12f, p.y * 0.85f + Cavern.Noise(p * 0.3f, 5) * 1.6f, p.z * 0.12f), 3);
            var c = Color.Lerp(a, b, Mathf.SmoothStep(0.25f, 0.75f, t));
            c = Color.Lerp(c, low, 0.6f * Mathf.Clamp01(1f - p.y / 1.6f));
            if (n.y > 0.45f) c = Color.Lerp(c, Moss, moss * Mathf.Clamp01((n.y - 0.45f) * 2.2f)
                * Mathf.Clamp01(Cavern.Noise(p * 0.7f, 9) * 2f - 0.5f));
            return Mats.Shade((Color32)c, Mathf.Lerp(p.z < 17f ? 0.74f : 0.55f, 1.06f, open) * (0.94f + 0.12f * rnd));
        }

        Color32 Paint(Vector3 p, Vector3 n, float open, float rnd)
        {
            var d = DeepIn(p);
            float violet = Smooth(17f, 12.5f, Mathf.Abs(d.x)) * Smooth(13f, 10f, Mathf.Abs(d.z));
            if (Wet(p))
            {
                if (violet > 0.5f) return Strata(p, n, open, rnd, DeepA, DeepB, DeepLow, 0f);
                bool bed = n.y > 0.5f;
                if (p.x > 26f) return Strata(p, n, open, rnd, ShaA, ShaB, bed ? ShaSand : ShaLow, 0f);
                if (p.x > -16f && p.z > 60f || p.z > 80f) return Strata(p, n, open, rnd, BigA, BigB, bed ? BigSand : BigLow, 0f);
                return Strata(p, n, open, rnd, WetA, WetB, bed ? Sand : WetLow, 0f);
            }
            float gro = Smooth(-24f, -17f, p.x) * Smooth(38f, 44f, p.z), tun = Smooth(16f, 21f, p.x), dom = Smooth(80f, 86f, p.z)
                * Smooth(-44f, -36f, p.x);
            Color a = Color.Lerp(Color.Lerp(Color.Lerp(GalA, GroA, gro), TunA, tun), DomA, dom),
                b = Color.Lerp(Color.Lerp(Color.Lerp(GalB, GroB, gro), TunB, tun), DomB, dom),
                low = Color.Lerp(Color.Lerp(Color.Lerp(GalLow, GroLow, gro), TunLow, tun), DomLow, dom);
            return Strata(p, n, open, rnd, Color.Lerp(a, DeepA, violet), Color.Lerp(b, DeepB, violet), Color.Lerp(low, DeepLow, violet),
                Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(0.5f, 0.7f, gro), 0.2f, tun), 0.85f, dom) * (1f - violet));
        }
    }
}

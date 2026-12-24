using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // ====================================================================== 18 Sea Life Bay Ocean Park
    // A whole theme park on a 116 x 85 m lot by the sea. Behind the plaza (gate, whale fountain, carousel, Ferris wheel, food
    // stands) stand five giant tanks you clean from the floor with pole tools and from the inside at full size:
    //   THE BIG BLUE    36 x 11 x 14 m in the main hall, a gallery all round its top (stair tower or glass lift)
    //   SHARK TUNNEL    two 24 x 7 x 7 m tanks left and right of a glass vault with sharks overhead
    //   KELP CATHEDRAL  a round tower 10 m across and 12 m tall inside a spiral ramp and a glass dome
    //   SPLASH ARENA    22 x 6 x 11 m in the open air, a grandstand in front, dolphins leaping
    // plus four ordinary tanks in the lobby. A giant tank is an ordinary tank scaled up (TankSpec.big). Which of them are
    // dirty today comes from the job's seed (Jobs.ParkToday). ParkView moves the show animals, the rides and the lift.
    // Site-local frame: the front (street) is +z, the lot runs x -58..58, z -40..44.
    public static partial class Locations
    {
        /// <summary>Gallery decks lie this far below the glass rim: you hop over it to get in, you don't stumble in.</summary>
        const float DeckDown = 0.4f;

        // ------------------------------------------------------------------ building blocks
        static MeshRenderer Shell(Transform root, string name, MB mb, bool collider = true)
        {
            var go = EnvArt.Obj(name, mb, root, Vector3.zero, 0, false);
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            return go.GetComponent<MeshRenderer>();
        }

        /// <summary>A railing along a path (root-local floor points, sloped stretches allowed): posts, a handrail, glass panels or
        /// three wires, and a player-only collider per stretch.</summary>
        static void RailPath(Transform root, string name, Color32 metal, Material glass, params Vector3[] p)
        {
            var mb = new MB();
            var gl = new MB();
            bool anyGlass = false;
            var cols = new GameObject(name + "Col") { layer = Layers.PlayerBlock };
            cols.transform.SetParent(root, false);
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 a = p[i], b = p[i + 1];
                float len = Vector3.Distance(a, b);
                if (len < 0.05f) continue;
                int posts = Mathf.Max(1, Mathf.CeilToInt(len / 1.7f));
                for (int k = 0; k <= posts; k++)
                {
                    if (k == 0 && i > 0) continue;
                    mb.Cylinder(Vector3.Lerp(a, b, k / (float)posts), 1.05f, 0.03f, 0.03f, 6, metal);
                }
                mb.Tube(new[] { a + Vector3.up * 1.06f, b + Vector3.up * 1.06f }, new[] { 0.042f, 0.042f }, 7, metal);
                if (glass != null)
                {
                    var n = Vector3.Cross(Vector3.up, b - a).normalized * 0.008f;
                    gl.QuadFace(a + n + Vector3.up * 0.1f, b + n + Vector3.up * 0.1f, b + n + Vector3.up * 0.98f,
                        a + n + Vector3.up * 0.98f, C("bfe8f4"), true);
                    anyGlass = true;
                }
                else for (int k = 0; k < 3; k++)
                    mb.Tube(new[] { a + Vector3.up * (0.22f + k * 0.27f), b + Vector3.up * (0.22f + k * 0.27f) }, new[] { 0.012f, 0.012f },
                        4, metal);
                var c = new GameObject("c") { layer = Layers.PlayerBlock };
                c.transform.SetParent(cols.transform, false);
                c.transform.localPosition = (a + b) * 0.5f + Vector3.up * 0.58f;
                c.transform.localRotation = Quaternion.LookRotation((b - a).normalized);
                c.AddComponent<BoxCollider>().size = new Vector3(0.08f, 1.16f, len);
            }
            EnvArt.Obj(name, mb, root, Vector3.zero, 0, false);
            if (anyGlass) Mats.MakeObj(name + "Glass", gl.ToMesh(name + "g"), glass, root, false);
        }

        /// <summary>An open flight: treads between two stringers, one smooth sloped collider everybody (players, props, NPC
        /// paths, aim rays) meets.</summary>
        static void Flight(Transform root, string name, Vector3 foot, float yaw, float width, float rise, int n, float tread,
            Color32 treadC, Color32 steel)
        {
            float h = rise / n, run = n * tread;
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = foot;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            var mb = new MB();
            for (int i = 0; i < n; i++)
            {
                mb.Box(new Vector3(0, (i + 1) * h - 0.03f, (i + 0.5f) * tread), new Vector3(width - 0.12f, 0.06f, tread + 0.03f), treadC);
                mb.Box(new Vector3(0, (i + 1) * h - 0.012f, i * tread + 0.012f), new Vector3(width - 0.12f, 0.03f, 0.05f), C("ffd23f"));
            }
            foreach (var sx in new[] { -1f, 1f })
                HouseArt.Beam(mb, new Vector3(sx * (width * 0.5f - 0.04f), -0.02f, 0),
                    new Vector3(sx * (width * 0.5f - 0.04f), rise - 0.06f, run), 0.08f, 0.3f, steel);
            Mats.MakeObj(name + "Steps", mb.ToMesh(name), Mats.Vertex, t);
            var a = new Vector3(0, h * 0.7f, 0);
            var b = new Vector3(0, rise, (n - 1) * tread + 0.05f);
            float ang = Mathf.Atan2(b.y - a.y, b.z - a.z) * Mathf.Rad2Deg;
            var ramp = new GameObject(name + "Ramp");
            ramp.transform.SetParent(t, false);
            ramp.transform.localRotation = Quaternion.Euler(-ang, 0, 0);
            ramp.transform.localPosition = (a + b) * 0.5f - ramp.transform.localRotation * Vector3.up * 0.1f;
            ramp.AddComponent<BoxCollider>().size = new Vector3(width, 0.2f, Vector3.Distance(a, b) + 0.12f);
        }

        /// <summary>A free-standing stair tower: an even number of flights going back and forth between two landings. In the tower's
        /// frame the first flight's foot is at z = 0 in the lane x 0..w climbing +z; you arrive at height <paramref name="rise"/> on the
        /// near landing (z -(w+0.1)..0). <paramref name="open"/> = the side of that landing that leads off: -1 low x, +1 high x, 0 the -z
        /// edge. Turned in steps of 90 degrees only. Returns the arrival landing's rect.</summary>
        static Rect StairTower(Transform root, string name, Vector3 o, float yaw, float w, float rise, int flights, int open, Color32 tread,
            Color32 steel, Color32 chrome, float treadLen = 0.31f)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 P(float x, float y, float z) => o + q * new Vector3(x, y, z);
            Rect R(float x0, float z0, float x1, float z1)
            {
                var a = P(x0, 0, z0);
                var b = P(x1, 0, z1);
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
            }
            float fr = rise / flights;
            int n = Mathf.RoundToInt(fr / 0.18f);
            float run = n * treadLen, W2 = w * 2f + 0.15f, L = w + 0.1f;
            Rect arrival = default;
            for (int f = 0; f < flights; f++)
            {
                bool back = (f & 1) == 1;
                float x = back ? w * 1.5f + 0.15f : w * 0.5f, z0 = back ? run : 0, z1 = back ? 0 : run;
                Flight(root, name + "F" + f, P(x, f * fr, z0), yaw + (back ? 180 : 0), w, fr, n, treadLen, tread, steel);
                foreach (var sx in new[] { -1f, 1f })
                    RailPath(root, name + "R", chrome, null, P(x + sx * (w * 0.5f - 0.05f), f * fr, z0),
                        P(x + sx * (w * 0.5f - 0.05f), (f + 1) * fr, z1));
                float top = (f + 1) * fr;
                if (!back)
                {
                    Slab(root, name + "Far" + f, R(0, run, W2, run + L), o.y + top, tread, steel, steel);
                    RailPath(root, name + "R", chrome, null, P(0.05f, top, run), P(0.05f, top, run + L - 0.05f),
                        P(W2 - 0.05f, top, run + L - 0.05f), P(W2 - 0.05f, top, run));
                }
                else
                {
                    bool last = f == flights - 1;
                    var rr = R(0, -L, W2, 0);
                    Slab(root, name + "Near" + f, rr, o.y + top, tread, steel, steel);
                    if (last) arrival = rr;
                    if (!last || open != -1) RailPath(root, name + "R", chrome, null, P(0.05f, top, 0), P(0.05f, top, -L + 0.05f));
                    if (!last || open != 1) RailPath(root, name + "R", chrome, null, P(W2 - 0.05f, top, 0), P(W2 - 0.05f, top, -L + 0.05f));
                    if (!last || open != 0)
                        RailPath(root, name + "R", chrome, null, P(0.05f, top, -L + 0.05f), P(W2 - 0.05f, top, -L + 0.05f));
                    // no flight goes on from here
                    if (last) RailPath(root, name + "R", chrome, null, P(0.05f, top, -0.02f), P(w, top, -0.02f));
                }
            }
            // four columns
            var col = new MB();
            var cols = new List<Vector3> { P(-0.02f, 0, run + L), P(W2 + 0.02f, 0, run + L), P(-0.02f, 0, -L), P(W2 + 0.02f, 0, -L) };
            foreach (var c in cols) col.Cylinder(c, rise, 0.1f, 0.1f, 10, steel);
            var go = EnvArt.Obj(name + "Posts", col, root, Vector3.zero, 0, false);
            foreach (var c in cols)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = c + Vector3.up * rise * 0.5f;
                bc.size = new Vector3(0.2f, rise, 0.2f);
            }
            return arrival;
        }

        /// <summary>A curved deck between two radii: a level ring or (y0 != y1) a spiral ramp. Angles in degrees, 0 = +x, 90 =
        /// +z.</summary>
        static void ArcDeck(Transform root, string name, Vector3 c, float r0, float r1, float a0, float a1, float y0, float y1, int segs,
            float thick, Color32 topC, Color32 sideC)
        {
            var it = new List<Vector3>();
            var ot = new List<Vector3>();
            var ib = new List<Vector3>();
            var ob = new List<Vector3>();
            var tc = new List<Color32>();
            var sc = new List<Color32>();
            for (int i = 0; i <= segs; i++)
            {
                float k = i / (float)segs, a = Mathf.Lerp(a0, a1, k) * Mathf.Deg2Rad, y = Mathf.Lerp(y0, y1, k);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                it.Add(c + d * r0 + Vector3.up * y);
                ot.Add(c + d * r1 + Vector3.up * y);
                ib.Add(c + d * r0 + Vector3.up * (y - thick));
                ob.Add(c + d * r1 + Vector3.up * (y - thick));
                tc.Add(topC);
                sc.Add(sideC);
            }
            var mb = new MB();
            mb.Strip(it, ot, tc, tc);
            mb.Strip(ib, ob, sc, sc);
            mb.Strip(it, ib, sc, sc);
            mb.Strip(ot, ob, sc, sc);
            mb.QuadFace(it[0], ot[0], ob[0], ib[0], sideC, true);
            mb.QuadFace(it[segs], ot[segs], ob[segs], ib[segs], sideC, true);
            Shell(root, name, mb);
        }

        /// <summary>A rolling painted wave on a wall: from the ground up to a sine edge.</summary>
        static void WaveBand(MB mb, Vector3 from, Vector3 to, Vector3 outward, float y0, float y1, float amp, float wave, float phase,
            Color32 c)
        {
            float len = Vector3.Distance(from, to);
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 0.7f));
            var a = new List<Vector3>();
            var b = new List<Vector3>();
            var ca = new List<Color32>();
            for (int i = 0; i <= n; i++)
            {
                float s = len * i / n;
                var p = Vector3.Lerp(from, to, i / (float)n) + outward;
                a.Add(p + Vector3.up * y0);
                b.Add(p + Vector3.up * (y1 + Mathf.Sin(s / wave * Mathf.PI * 2f + phase) * amp));
                ca.Add(c);
            }
            mb.Strip(a, b, ca, ca);
        }

        /// <summary>One wall of a park building: white cladding with holes (offset along the wall, width, height) and three painted
        /// waves rolling along its foot.</summary>
        static void ParkWall(MB mb, MB paint, Vector3 a, Vector3 b, float h, params Vector3[] holes)
        {
            const float T = 0.36f;
            // outward: right of a→b... walls are listed so that this points out
            float len = Vector3.Distance(a, b);
            var d = (b - a) / len;
            var o = new Vector3(d.z, 0, -d.x);
            var hs = new List<Vector3>(holes);
            hs.Sort((p, q) => p.x.CompareTo(q.x));
            float cur = 0;
            void Seg(float s0, float s1, float y0, float y1)
            {
                if (s1 - s0 < 0.01f || y1 - y0 < 0.01f) return;
                var c = a + d * ((s0 + s1) * 0.5f) + o * (T * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f);
                mb.Box(c, new Vector3(Mathf.Abs(d.x) * (s1 - s0) + Mathf.Abs(o.x) * T, y1 - y0,
                    Mathf.Abs(d.z) * (s1 - s0) + Mathf.Abs(o.z) * T), C("d3dbdd"));
                if (y0 > 0.01f) return;
                Vector3 p0 = a + d * s0, p1 = a + d * s1;
                float ph = s0;
                WaveBand(paint, p0, p1, o * (T + 0.03f), 0.02f, h * 0.36f, h * 0.05f, 9f, ph * 0.7f, C("8fd8ea"));
                WaveBand(paint, p0, p1, o * (T + 0.06f), 0.02f, h * 0.25f, h * 0.045f, 7f, ph * 0.9f + 1.3f, C("3aa6cc"));
                WaveBand(paint, p0, p1, o * (T + 0.09f), 0.02f, h * 0.13f, h * 0.035f, 5.4f, ph * 1.16f + 2.6f, C("1c6a9c"));
            }
            foreach (var ho in hs)
            {
                float s0 = ho.x - ho.y * 0.5f, s1 = ho.x + ho.y * 0.5f;
                Seg(cur, s0, 0, h);
                Seg(s0, s1, ho.z, h);
                cur = s1;
            }
            Seg(cur, len, 0, h);
            // a teal cornice
            var cc = a + d * (len * 0.5f) + o * (T * 0.5f) + Vector3.up * (h + 0.18f);
            mb.Box(cc, new Vector3(Mathf.Abs(d.x) * (len + 0.8f) + Mathf.Abs(o.x) * 0.7f, 0.36f,
                Mathf.Abs(d.z) * (len + 0.8f) + Mathf.Abs(o.z) * 0.7f), C("1f8fb4"));
        }

        /// <summary>A tank of the park. As scenery (seen from the town) there are no real tanks: a glowing block of sea stands
        /// in.</summary>
        static void ParkTank(Transform root, LocInfo info, System.Random rng, string title, int big, Vector3 size, int shape, Vector3 pos,
            float yaw, int background, int substrate, int decor, int fishN, params string[] fish)
        {
            var spec = new TankSpec { size = size, big = big, frame = big > 1 ? 0 : 5, stand = big > 1 ? 0 : 4, standHeight = big > 1 ? 0
                : 0.4f, substrate = substrate, background = background, shape = shape, water = Water.Salt, seed = rng.Next() };
            info.tankSlots.Add(new TankSlot { spec = spec, pos = pos, yaw = yaw, title = title, decor = decor, fishN = fishN,
                fish = fish });
            if (!Scenic) return;
            var mb = new MB();
            var s = spec.WorldSize;
            float y0 = spec.standHeight;
            Color32 deep = G("1a78ae"), light = G("58c4e4");
            if (shape == TankShape.Round)
            {
                mb.Cylinder(new Vector3(0, y0, 0), s.y * 0.8f, s.x * 0.7f, s.x * 0.7f, 24, deep, false);
                mb.Cylinder(new Vector3(0, y0 + s.y * 0.8f, 0), s.y * 0.2f, s.x * 0.7f, s.x * 0.7f, 24, light);
            }
            else
            {
                mb.Box(new Vector3(0, y0 + s.y * 0.4f, 0), new Vector3(s.x, s.y * 0.8f, s.z), deep);
                mb.Box(new Vector3(0, y0 + s.y * 0.87f, 0), new Vector3(s.x, s.y * 0.14f, s.z), light);
            }
            EnvArt.Obj("Sea_" + title, mb, root, pos, yaw, false);
        }

        /// <summary>A food or souvenir stand: a counter under a striped canopy, open to its front (+z).</summary>
        static void Kiosk(Transform root, string sign, Vector3 pos, float yaw, Color32 body, Color32 stripe, int topper)
        {
            var mb = new MB();
            const float W = 3.6f, D = 2.4f, Hh = 2.7f;
            mb.Box(new Vector3(0, Hh * 0.5f, -D * 0.5f), new Vector3(W, Hh, 0.12f), body);
            foreach (var sx in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sx * W * 0.5f, Hh * 0.5f, -D * 0.25f), new Vector3(0.12f, Hh, D * 0.5f), body);
                mb.Cylinder(new Vector3(sx * (W * 0.5f - 0.02f), 0, D * 0.5f), Hh, 0.06f, 0.06f, 8, C("f2f6f8"));
            }
            mb.Box(new Vector3(0, 0.5f, D * 0.42f), new Vector3(W, 1.0f, 0.5f), body);
            mb.Box(new Vector3(0, 1.03f, D * 0.42f), new Vector3(W + 0.1f, 0.07f, 0.66f), C("f2f6f8"));
            for (int i = 0; i < 4; i++)
                mb.Box(new Vector3(-1.2f + i * 0.8f, 1.55f + (i % 2) * 0.35f, -D * 0.5f + 0.2f), new Vector3(0.5f, 0.5f, 0.2f),
                    i % 2 == 0 ? stripe : C("ffd23f"));
            const int N = 9;
            for (int i = 0; i < N; i++)
            {
                float x0 = -W * 0.5f - 0.3f + i * (W + 0.6f) / N, x1 = x0 + (W + 0.6f) / N;
                var c = i % 2 == 0 ? stripe : C("fbfbf6");
                mb.QuadFace(new Vector3(x0, Hh + 0.75f, -D * 0.6f), new Vector3(x1, Hh + 0.75f, -D * 0.6f),
                    new Vector3(x1, Hh - 0.05f, D * 0.5f + 0.7f), new Vector3(x0, Hh - 0.05f, D * 0.5f + 0.7f), c, true);
                mb.QuadFace(new Vector3(x0, Hh - 0.05f, D * 0.5f + 0.7f), new Vector3(x1, Hh - 0.05f, D * 0.5f + 0.7f),
                    new Vector3(x1, Hh - 0.33f, D * 0.5f + 0.7f), new Vector3(x0, Hh - 0.33f, D * 0.5f + 0.7f), c, true);
            }
            if (topper == 0) TownArt.FishStatue(mb, new Vector3(0, Hh + 0.35f, -0.3f), 0.8f, C("ff8a3a"));
            else if (topper == 1)
            {
                mb.Cone(new Vector3(0, Hh + 0.3f, -0.2f) + Vector3.up * 0.9f, -0.95f, 0.36f, 14, C("e0a860"));
                mb.Sphere(new Vector3(0, Hh + 1.35f, -0.2f), 0.44f, C("ffb8d0"), 8, 12);
                mb.Sphere(new Vector3(0, Hh + 1.85f, -0.2f), 0.34f, C("bff0e0"), 8, 12);
                mb.Sphere(new Vector3(0.05f, Hh + 2.24f, -0.2f), 0.09f, C("e02a3a"), 6, 8);
            }
            else if (topper == 2)
            {
                mb.Sphere(new Vector3(0, Hh + 1.05f, -0.3f), new Vector3(0.8f, 0.55f, 0.5f), C("5a8ac0"), 8, 12);
                mb.Sphere(new Vector3(0.95f, Hh + 1.25f, -0.3f), new Vector3(0.16f, 0.42f, 0.1f), C("5a8ac0"), 6, 8);
                foreach (var ez in new[] { 0.12f, -0.72f }) mb.Sphere(new Vector3(-0.5f, Hh + 1.2f, ez), 0.07f, C("1a1a22"), 6, 8);
            }
            var go = EnvArt.Obj("Kiosk", mb, root, pos, yaw, false);
            void Col(Vector3 c, Vector3 s)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = c;
                bc.size = s;
            }
            Col(new Vector3(0, Hh * 0.5f, -D * 0.5f), new Vector3(W, Hh, 0.2f));
            Col(new Vector3(0, 0.55f, D * 0.42f), new Vector3(W, 1.1f, 0.6f));
            foreach (var sx in new[] { -1f, 1f }) Col(new Vector3(sx * W * 0.5f, Hh * 0.5f, 0), new Vector3(0.14f, Hh, D));
            Label(go.transform, sign, new Vector3(0, Hh - 0.2f, D * 0.5f + 0.73f), 0, 0.3f, H("16324a"));
        }

        /// <summary>A palm (the pack's, or a drawn one).</summary>
        static void PalmTree(Transform root, Vector3 pos, System.Random r, float size = 1.15f)
        {
            MB mb = null;
            for (int i = 0; i < 6; i++) // (the pack also has a stumpy pineapple of a palm: not here)
            {
                mb = NatureArt.Tree(NatureArt.Kind.Palm, r, false, size);
                if (mb == null) break;
                float top = 0;
                foreach (var v in mb.V) top = Mathf.Max(top, v.y);
                if (top > 3.6f * size) break;
            }
            if (mb == null)
            {
                mb = new MB();
                float h = 5.2f + (float)r.NextDouble() * 1.6f, lean = 0.5f;
                var path = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float k = i / 6f;
                    path.Add(new Vector3(lean * k * k, h * k, 0));
                    rad.Add(Mathf.Lerp(0.2f, 0.11f, k));
                }
                mb.Tube(path, rad, 8, C("a08058"));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var s = new Vector3(-d.z, 0, d.x);
                    var top = new Vector3(lean, h, 0);
                    var pa = new List<Vector3>();
                    var pb = new List<Vector3>();
                    var ca = new List<Color32>();
                    for (int k = 0; k <= 5; k++)
                    {
                        float t = k / 5f;
                        var p = top + d * (t * 2.3f) + Vector3.up * (0.55f * t - 1.9f * t * t);
                        float w = 0.32f * Mathf.Sin(Mathf.PI * (0.12f + 0.86f * t));
                        pa.Add(p - s * w);
                        pb.Add(p + s * w);
                        ca.Add(Mats.Shade(C("4aa84a"), 1f - 0.2f * t));
                    }
                    mb.Strip(pa, pb, ca, ca);
                }
            }
            TreeObj(root, mb, pos, (float)r.NextDouble() * 360f, "Palm");
        }

        // the colours of the place
        static readonly Color32 ParkSteel = C("3a4a58"), ParkChrome = C("d4dce2"), ParkTread = C("5c7484"),
            ParkDeckC = C("4c8ca4"), ParkDeckB = C("1c3a50"), ParkWhite = C("f2f6f8");

        // ------------------------------------------------------------------ the park
        static void SeaLife(Transform root, LocInfo info, System.Random rng)
        {
            Lights(H("fff0d6"), 1.0f, new Vector3(46, 214, 0), H("7098c4"), H("4c5a54"), H("3a8ae0"), H("cdeeff"), H("5a6e7c"));
            var r = new System.Random(rng.Next());
            var pv = root.gameObject.AddComponent<ParkView>();
            pv.Setup(root, info, !Scenic);
            Material glass = Mats.Glass();
            glass.SetColor("_Tint", new Color(0.62f, 0.88f, 1f, 0.16f));
            var lot = SiteLotLocal(18);

            SeaLifeGround(root, rng, lot);
            BigBlue(root, info, rng, r, pv, glass);
            SharkTunnel(root, info, rng, pv, glass);
            KelpCathedral(root, info, rng, r, pv, glass);
            SplashArena(root, info, rng, r, pv);
            SeaLifePlaza(root, info, r, pv, lot);
            SeaLifeCrew(root, info);
        }

        static void SeaLifeGround(Transform root, System.Random rng, Rect lot)
        {
            // ================================================== ground
            Outside(root, new Vector3(0, 0, (lot.yMin + lot.yMax) * 0.5f), new Vector2(lot.width, lot.height), H("7cc860"), H("62b050"),
                rng, false);
            {
                var pm = Mats.Toon(Color.white, Tex.Tiles(H("c8b490"), H("bca680"), H("a08c68"), 4, true), false, 0.12f, 0.03f, "parkpave");
                pm.SetTextureScale(Mats._BaseMap, new Vector2(0.32f, 0.32f));
                var pave = new MB();
                var rects = new List<Rect> { Rect.MinMaxRect(-57.2f, 1.9f, 57.2f, 29.4f), Rect.MinMaxRect(26.5f, -39.6f, 57.2f, 1.9f),
                    Rect.MinMaxRect(-27.7f, -39.6f, -26.4f, 1.9f) };
                foreach (var q in rects)
                    pave.Box(new Vector3(q.center.x, -0.02f, q.center.y), new Vector3(q.width, 0.1f, q.height),
                        new Color32(255, 255, 255, 255));
                var go = Mats.MakeObj("Paving", pave.ToMesh("parkpave"), pm, root, false);
                go.GetComponent<MeshRenderer>().receiveShadows = true;
                foreach (var q in rects)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = new Vector3(q.center.x, -0.02f, q.center.y);
                    bc.size = new Vector3(q.width, 0.1f, q.height);
                }
                // the drop-off in front of the gate
                var asp = new MB();
                asp.Box(new Vector3(0, -0.035f, (29.4f + lot.yMax) * 0.5f), new Vector3(114.4f, 0.1f, lot.yMax - 29.4f), C("565a64"));
                var ag = EnvArt.Obj("DropOff", asp, root, Vector3.zero, 0);
                ag.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var line = new MB();
                for (int i = 0; i < 9; i++)
                {
                    float x = 14f + i * 3.2f;
                    line.Box(new Vector3(x, 0.02f, 35.2f), new Vector3(0.12f, 0.03f, 5.4f), C("f0f0e6"));
                }
                for (int i = 0; i < 8; i++)
                    // the crossing from the bus stop to the gate
                    line.Box(new Vector3(-3.6f + i * 1.03f, 0.02f, 37.6f), new Vector3(0.55f, 0.03f, 13.6f), C("f0f0e6"));
                // the river: blue mosaic ribbons from the gate to every tank
                void River(params Vector2[] p)
                {
                    Color32[] cs = { C("1f7fb0"), C("4ab8d8"), C("a8e4ee") };
                    float[] ws = { 1.5f, 1.05f, 0.4f };
                    for (int k = 0; k < 3; k++)
                    {
                        var a = new List<Vector3>();
                        var b = new List<Vector3>();
                        var ca = new List<Color32>();
                        int n = 28;
                        for (int i = 0; i <= n; i++)
                        {
                            float t = i / (float)n;
                            Vector2 At(float u)
                            {
                                u = Mathf.Clamp01(u);
                                float v = u * (p.Length - 1);
                                int j = Mathf.Min((int)v, p.Length - 2);
                                float f = v - j;
                                var p0 = p[Mathf.Max(0, j - 1)];
                                var p1 = p[j];
                                var p2 = p[j + 1];
                                var p3 = p[Mathf.Min(p.Length - 1, j + 2)];
                                return 0.5f
                                    * (2f * p1 + (p2 - p0) * f + (2f * p0 - 5f * p1 + 4f * p2 - p3) * f * f
                                        + (3f * p1 - p0 - 3f * p2 + p3) * f * f * f);
                            }
                            var c = At(t);
                            var d = (At(t + 0.01f) - At(t - 0.01f)).normalized;
                            var s = new Vector2(-d.y, d.x) * ws[k] * (0.85f + 0.15f * Mathf.Sin(i * 0.9f + k));
                            a.Add(new Vector3(c.x - s.x, 0.045f + k * 0.012f, c.y - s.y));
                            b.Add(new Vector3(c.x + s.x, 0.045f + k * 0.012f, c.y + s.y));
                            ca.Add(cs[k]);
                        }
                        line.Strip(a, b, ca, ca);
                    }
                }
                River(new Vector2(0, 28.6f), new Vector2(-1.2f, 23f), new Vector2(-5.6f, 17f), new Vector2(-5.4f, 9f),
                    new Vector2(-1f, 4.5f), new Vector2(0, 2.4f));
                River(new Vector2(-5.6f, 15.5f), new Vector2(-14f, 9.5f), new Vector2(-28f, 9f), new Vector2(-40f, 6f),
                    new Vector2(-42f, 2.4f));
                River(new Vector2(0.4f, 26f), new Vector2(7f, 21f), new Vector2(17f, 12f), new Vector2(26f, 9.5f), new Vector2(31f, 2f),
                    new Vector2(30f, -14f));
                EnvArt.Obj("ParkLines", line, root, Vector3.zero, 0, false).GetComponent<MeshRenderer>().shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Tank 0: the Big Blue.</summary>
        static void BigBlue(Transform root, LocInfo info, System.Random rng, System.Random r, ParkView pv, Material glass)
        {
            // ================================================== 0 THE BIG BLUE
            {
                const float HX = 26f, Z0 = -38.5f, Z1 = 2f, Hh = 17f, tz = -27.6f;
                var st = new RoomStyle { wallA = H("12405e"), wallB = H("0e3450"), wallPattern = 0, floorA = H("2a5670"),
                    floorB = H("234a62"), floorType = 2, height = Hh, ceiling = H("123248"), trim = H("2a9ac0"), wainscot = 0 };
                Room(root, new Vector3(-HX, 0, Z0), new Vector3(HX, 0, Z1), st,
                    new List<Vector4> { new Vector4(0, 0, 34f, 12.6f), new Vector4(2, 14.25f, 4f, 3.6f),
                        new Vector4(3, -14.25f, 4f, 3.6f) }, null);
                var sh = new MB();
                var pt = new MB();
                ParkWall(sh, pt, new Vector3(HX + 0.12f, 0, Z1 + 0.12f), new Vector3(-HX - 0.12f, 0, Z1 + 0.12f), Hh + 0.6f,
                    new Vector3(HX + 0.12f, 34f, 12.6f));
                ParkWall(sh, pt, new Vector3(HX + 0.12f, 0, Z0 - 0.12f), new Vector3(HX + 0.12f, 0, Z1 + 0.12f), Hh + 0.6f,
                    new Vector3(-4f - Z0 + 0.12f, 4f, 3.6f));
                ParkWall(sh, pt, new Vector3(-HX - 0.12f, 0, Z1 + 0.12f), new Vector3(-HX - 0.12f, 0, Z0 - 0.12f), Hh + 0.6f,
                    new Vector3(Z1 + 0.12f + 4f, 4f, 3.6f));
                ParkWall(sh, pt, new Vector3(-HX - 0.12f, 0, Z0 - 0.12f), new Vector3(HX + 0.12f, 0, Z0 - 0.12f), Hh + 0.6f);
                Shell(root, "HallShell", sh, false);
                EnvArt.Obj("HallWaves", pt, root, Vector3.zero, 0, false);
                // the roof is a sea: long rollers in three blues
                var roof = new MB();
                float Roll(float x, float z) => 1.0f * Mathf.Sin(z * 0.42f + x * 0.05f) + 0.45f * Mathf.Sin(x * 0.3f + z * 0.12f);
                roof.Grid(new Vector3(0, Hh + 2.1f, (Z0 + Z1) * 0.5f), new Vector2(HX * 2f + 2.4f, Z1 - Z0 + 2.4f), 40, 44, ParkWhite, Roll,
                    (x, z) =>
                    {
                        float v = Mathf.Sin(z * 0.42f + x * 0.05f);
                        return v > 0.72f ? C("e8f8fc") : v > 0.1f ? C("58bcd8") : v > -0.55f ? C("2f94bc") : C("1f74a0");
                    });
                {
                    // skirt down to the cornice
                    float ex = HX + 1.2f, ez0 = Z0 - 1.2f, ez1 = Z1 + 1.2f, cz = (Z0 + Z1) * 0.5f, by = Hh + 0.8f;
                    void Skirt(Vector3 a, Vector3 b)
                    {
                        int n = 40;
                        var pa = new List<Vector3>();
                        var pb = new List<Vector3>();
                        var ca = new List<Color32>();
                        for (int i = 0; i <= n; i++)
                        {
                            var p = Vector3.Lerp(a, b, i / (float)n);
                            pa.Add(new Vector3(p.x, by, p.z));
                            pb.Add(new Vector3(p.x, Hh + 2.1f + Roll(p.x, p.z - cz), p.z));
                            ca.Add(C("1f74a0"));
                        }
                        roof.Strip(pa, pb, ca, ca);
                    }
                    Skirt(new Vector3(-ex, 0, ez1), new Vector3(ex, 0, ez1));
                    Skirt(new Vector3(-ex, 0, ez0), new Vector3(ex, 0, ez0));
                    Skirt(new Vector3(-ex, 0, ez0), new Vector3(-ex, 0, ez1));
                    Skirt(new Vector3(ex, 0, ez0), new Vector3(ex, 0, ez1));
                }
                Shell(root, "WaveRoof", roof, false);
                FacadeSign(root, "SEA LIFE BAY", new Vector3(0, 15.1f, Z1 + 0.62f), new Vector2(30f, 3.5f), C("12608e"), C("ffd23f"),
                    Color.white, 2.9f, true);
                Octopus(root, new Vector3(18.5f, Hh + 2.4f, -1.5f));

                float deck = 0.028f * 12 + 11f - DeckDown;
                ParkTank(root, info, rng, "The Big Blue", 12, new Vector3(3f, 11f / 12f, 1.15f), 0, new Vector3(0, 0, tz), 0, BackArt.Reef,
                    FloorArt.Coral, 9, 26, "Spotted Eagle Ray", "Yellow Tang", "Blue Tang", "Green Chromis", "Emperor Angelfish",
                    "Blue Damselfish", "Green Chromis", "Moorish Idol", "Bamboo Shark", "Yellow Tang", "Green Chromis", "Blue Tang",
                    "Blue Damselfish");
                pv.BigBlue(new Vector3(0, 0, tz));
                // the machine room behind the rock wall, its roof is the back gallery
                var mr = new MB();
                mr.Box(new Vector3(0, (deck - 0.3f) * 0.5f, -37.4f), new Vector3(37.2f, deck - 0.3f, 2.1f), C("12364e"));
                foreach (var sx in new[] { -1f, 1f })
                    mr.Box(new Vector3(sx * 18.45f, (deck - 0.3f) * 0.5f, -36.3f), new Vector3(0.3f, deck - 0.3f, 4.2f), C("12364e"));
                Shell(root, "MachineRoom", mr);
                Slab(root, "GalleryFront", Rect.MinMaxRect(-21.6f, -20.38f, 21.6f, -16.6f), deck, ParkDeckC, ParkDeckB, C("40c8e0"));
                Slab(root, "GalleryL", Rect.MinMaxRect(-21.6f, -38.4f, -18.3f, -20.38f), deck, ParkDeckC, ParkDeckB, C("40c8e0"));
                Slab(root, "GalleryR", Rect.MinMaxRect(18.3f, -38.4f, 21.6f, -20.38f), deck, ParkDeckC, ParkDeckB, C("40c8e0"));
                Slab(root, "GalleryBack", Rect.MinMaxRect(-18.3f, -38.4f, 18.3f, -34.85f), deck, ParkDeckC, ParkDeckB, C("40c8e0"));
                var pil = new MB();
                var pcs = new List<Vector3>();
                foreach (var sx in new[] { -1f, 1f }) foreach (var pz in new[] { -17f, -22.5f, -28f, -33.5f })
                    pcs.Add(new Vector3(sx * 21.3f, 0, pz));
                foreach (var p in pcs)
                {
                    pil.Cylinder(p, deck - 0.3f, 0.2f, 0.2f, 12, ParkSteel);
                    pil.Cylinder(p, 0.4f, 0.34f, 0.3f, 12, C("40c8e0"));
                }
                var pgo = EnvArt.Obj("GalleryPillars", pil, root, Vector3.zero, 0, false);
                foreach (var p in pcs)
                {
                    var bc = pgo.AddComponent<BoxCollider>();
                    bc.center = p + Vector3.up * deck * 0.5f;
                    bc.size = new Vector3(0.42f, deck, 0.42f);
                }
                // way up on the right: the stair tower
                var arr = StairTower(root, "BlueStairs", new Vector3(21.75f, 0, -17.3f), 0, 1.9f, deck, 4, -1, ParkTread, ParkSteel,
                    ParkChrome);
                // way up on the left: the glass lift
                Lift(root, info, glass, new Vector3(-23.5f, 0, -18.2f), deck, 0, 90, ParkSteel, ParkChrome);
                Slab(root, "LiftBridge", Rect.MinMaxRect(-22.15f, -19.45f, -21.6f, -16.95f), deck, ParkDeckC, ParkDeckB, C("40c8e0"));
                // rails: outer edges, open where the stairs and the lift come in
                RailPath(root, "GalRail", ParkChrome, glass, new Vector3(-21.5f, deck, -16.72f), new Vector3(21.5f, deck, -16.72f),
                    new Vector3(21.5f, deck, arr.yMax));
                RailPath(root, "GalRail", ParkChrome, glass, new Vector3(21.5f, deck, arr.yMin), new Vector3(21.5f, deck, -38.3f));
                RailPath(root, "GalRail", ParkChrome, glass, new Vector3(-21.5f, deck, -16.72f), new Vector3(-21.5f, deck, -16.95f));
                RailPath(root, "GalRail", ParkChrome, glass, new Vector3(-21.5f, deck, -19.45f), new Vector3(-21.5f, deck, -38.3f));
                // the name on the gallery's fascia
                var fas = new MB();
                fas.Box(new Vector3(0, deck - 0.85f, -16.52f), new Vector3(43.2f, 1.5f, 0.12f), C("0e3a58"));
                fas.Box(new Vector3(0, deck - 1.62f, -16.5f), new Vector3(43.2f, 0.08f, 0.18f), G("40e0ff"));
                fas.Box(new Vector3(0, deck - 0.08f, -16.5f), new Vector3(43.2f, 0.06f, 0.18f), G("40e0ff"));
                EnvArt.Obj("Fascia", fas, root, Vector3.zero, 0, false);
                Label(root, "THE BIG BLUE", new Vector3(0, deck - 0.86f, -16.44f), 0, 1.25f, H("c8f4ff"), true);
                Label(root, "5,400,000 LITRES OF OCEAN", new Vector3(-14.5f, deck - 0.88f, -16.44f), 0, 0.5f, H("7ad8f0"), true);
                Label(root, "DEPTH 10 M · DIVERS AT WORK", new Vector3(14.5f, deck - 0.88f, -16.44f), 0, 0.5f, H("7ad8f0"), true);

                // the lobby: jelly columns from the floor to the ceiling, four small tanks, a whale overhead
                foreach (var jp in new[] { new Vector3(-22.6f, 0, -12.2f), new Vector3(-22.6f, 0, -8.2f), new Vector3(-22.6f, 0, -0.6f),
                    new Vector3(22.8f, 0, -7.4f), new Vector3(22.8f, 0, -0.6f) })
                    pv.JellyColumn(jp, 1.35f, Hh, glass, r);
                ParkTank(root, info, rng, "Seahorse Nursery", 0, new Vector3(1.2f, 1.9f, 1.2f), 2, new Vector3(-12f, 0, -5.4f), 0, 0,
                    FloorArt.Seagrass, 3, 4, "Seahorse", "Leafy Seadragon");
                ParkTank(root, info, rng, "Clownfish Corner", 0, new Vector3(2.6f, 1.2f, 1.0f), 1, new Vector3(12f, 0, -5.4f), 0,
                    BackArt.Reef, FloorArt.White, 7, 6, "Clownfish", "Blue Damselfish", "Clownfish");
                ParkTank(root, info, rng, "Eel Grotto", 0, new Vector3(2.4f, 1.1f, 1.0f), 0, new Vector3(12f, 0, -11.2f), 0, BackArt.Wreck,
                    FloorArt.Planks, 6, 3, "Snowflake Moray", "Blue Ribbon Eel");
                ParkTank(root, info, rng, "Touch Pool", 0, new Vector3(2.6f, 0.45f, 1.4f), 0, new Vector3(-12f, 0, -11.2f), 0, 0,
                    FloorArt.Shells, 4, 3, "Picasso Triggerfish", "Blue Damselfish");
                Whale(root, new Vector3(0, 14.4f, -7.5f), 1.25f);
                foreach (var bx in new[] { -6.5f, 0f, 6.5f })
                    EnvArt.Obj("Bench", HouseArt.Bench(C("2a5a78")), root, new Vector3(bx, 0, -12.6f), 180);
                var fl = new MB();
                for (int k = 0; k < 14; k++) foreach (var sg in new[] { -1f, 1f })
                    fl.Cylinder(new Vector3(sg * 4.2f, 0, 0.6f - k * 1.15f), 0.02f, 0.09f, 0.09f, 8, G("60d8ff"));
                for (int k = 0; k < 24; k++)
                    fl.Box(new Vector3(-17.4f + k * 1.513f, 0.01f, -19.9f), new Vector3(0.9f, 0.03f, 0.1f), G("60d8ff"));
                EnvArt.Obj("FloorLights", fl, root, Vector3.zero, 0, false);
                PointLight(root, new Vector3(-10f, 8.5f, -11f), H("60b8f0"), 34, 14f);
                PointLight(root, new Vector3(10f, 8.5f, -11f), H("60b8f0"), 34, 14f);
                PointLight(root, new Vector3(0, 13.6f, -27f), H("a8ecff"), 30, 10f);
                info.visitSpots.AddRange(new[] { new Vector3(-13f, 0, -17.6f), new Vector3(-5f, 0, -18.2f), new Vector3(3f, 0, -17.4f),
                    new Vector3(11f, 0, -18f), new Vector3(-9.5f, 0, -6f), new Vector3(9.4f, 0, -7.4f), new Vector3(-9.6f, 0, -10.6f),
                    new Vector3(0, 0, -3f), new Vector3(-19.4f, 0, -9f), new Vector3(19.4f, 0, -4f) });
            }
        }

        /// <summary>Tanks 1 and 2: the shark tunnel.</summary>
        static void SharkTunnel(Transform root, LocInfo info, System.Random rng, ParkView pv, Material glass)
        {
            // ================================================== 1 + 2 SHARK TUNNEL
            {
                const float X0 = -56f, X1 = -28f, Z0 = -38.5f, Z1 = 2f, Hh = 11.5f, cx = -42f, tz = -22f;
                var st = new RoomStyle { wallA = H("0e2c44"), wallB = H("0b2438"), wallPattern = 0, floorA = H("24455a"),
                    floorB = H("1d3a4c"), floorType = 2, height = Hh, ceiling = H("0c2234"), trim = H("e8743a"), wainscot = 0 };
                Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1), st,
                    new List<Vector4> { new Vector4(0, 0, 11f, 6.4f), new Vector4(3, -14.25f, 4f, 3.6f) }, null);
                var sh = new MB();
                var pt = new MB();
                ParkWall(sh, pt, new Vector3(X1 + 0.12f, 0, Z1 + 0.12f), new Vector3(X0 - 0.12f, 0, Z1 + 0.12f), Hh + 0.6f,
                    new Vector3(14.12f, 11f, 6.4f));
                ParkWall(sh, pt, new Vector3(X1 + 0.12f, 0, Z0 - 0.12f), new Vector3(X1 + 0.12f, 0, Z1 + 0.12f), Hh + 0.6f,
                    new Vector3(-4f - Z0 + 0.12f, 4f, 3.6f));
                ParkWall(sh, pt, new Vector3(X0 - 0.12f, 0, Z1 + 0.12f), new Vector3(X0 - 0.12f, 0, Z0 - 0.12f), Hh + 0.6f);
                ParkWall(sh, pt, new Vector3(X0 - 0.12f, 0, Z0 - 0.12f), new Vector3(X1 + 0.12f, 0, Z0 - 0.12f), Hh + 0.6f);
                sh.Box(new Vector3(cx, Hh + 0.42f, (Z0 + Z1) * 0.5f), new Vector3(X1 - X0 + 0.4f, 0.12f, Z1 - Z0 + 0.4f), C("2f94bc"));
                Shell(root, "TunnelShell", sh, false);
                EnvArt.Obj("TunnelWaves", pt, root, Vector3.zero, 0, false);
                SharkMouth(root, new Vector3(cx, 0, Z1 + 0.5f));
                FacadeSign(root, "SHARK TUNNEL", new Vector3(cx, Hh - 0.6f, Z1 + 0.62f), new Vector2(15f, 2.0f), C("0e2c44"), C("e8743a"),
                    H("ffe0b0"), 1.6f, true);
                // the enclosed way from the main hall
                var ln = new MB();
                ln.Box(new Vector3(-27f, 3.75f, -4f), new Vector3(1.4f, 0.16f, 5f), C("1f8fb4"));
                foreach (var sz in new[] { -1f, 1f })
                    ln.Box(new Vector3(-27f, 1.85f, -4f + sz * 2.3f), new Vector3(1.4f, 3.7f, 0.2f), ParkWhite);
                Shell(root, "Link", ln);

                float deck = 0.028f * 9 + 7f - DeckDown;
                ParkTank(root, info, rng, "Shark Tunnel West", 9, new Vector3(24f / 9f, 7f / 9f, 7f / 9f), 0, new Vector3(-47.9f, 0, tz),
                    90, BackArt.Wreck, FloorArt.Sand, 6, 9, "Bamboo Shark", "Picasso Triggerfish", "Emperor Angelfish", "Bamboo Shark",
                    "Lionfish", "Yellow Tang");
                ParkTank(root, info, rng, "Shark Tunnel East", 9, new Vector3(24f / 9f, 7f / 9f, 7f / 9f), 0, new Vector3(-36.1f, 0, tz),
                    270, BackArt.Basalt, FloorArt.Black, 6, 9, "Bamboo Shark", "Goblin Shark", "Blue Tang", "Moorish Idol", "Bamboo Shark",
                    "Blue Damselfish");
                pv.TankSharks(new Vector3(-47.7f, 0, tz), 1);
                pv.TankSharks(new Vector3(-36.3f, 0, tz), 2);
                // the vault: glass over the corridor, sharks in the band of sea between it and the deck
                var va = new List<Vector3>();
                var vb = new List<Vector3>();
                var vc = new List<Color32>();
                for (int i = 0; i <= 16; i++)
                {
                    float a = Mathf.PI * i / 16f;
                    var p = new Vector3(cx + Mathf.Cos(a) * 2.16f, 2.5f + Mathf.Sin(a) * 1.95f, 0);
                    va.Add(p + Vector3.forward * -33.9f);
                    vb.Add(p + Vector3.forward * -10.1f);
                    vc.Add(C("bfe8f4"));
                }
                var vault = new MB();
                vault.Strip(va, vb, vc, vc);
                Mats.MakeObj("Vault", vault.ToMesh("vault"), glass, root, false);
                var ribs = new MB();
                for (int k = 0; k <= 8; k++)
                {
                    float z = -33.9f + k * 23.8f / 8f;
                    var pth = new List<Vector3> { new Vector3(cx + 2.16f, 0, z) };
                    var rd = new List<float> { 0.07f };
                    for (int i = 0; i <= 12; i++)
                    {
                        float a = Mathf.PI * i / 12f;
                        pth.Add(new Vector3(cx + Mathf.Cos(a) * 2.16f, 2.5f + Mathf.Sin(a) * 1.95f, z));
                        rd.Add(0.07f);
                    }
                    pth.Add(new Vector3(cx - 2.16f, 0, z));
                    rd.Add(0.07f);
                    ribs.Tube(pth, rd, 7, ParkSteel);
                }
                ribs.Box(new Vector3(cx, deck - 0.34f, tz), new Vector3(4.36f, 0.04f, 23.8f), G("3aa8dc"));  // the lit surface overhead
                foreach (var z in new[] { -10.0f, -34.0f })
                {
                    ribs.Box(new Vector3(cx, (deck + 4.5f) * 0.5f, z), new Vector3(4.4f, deck - 4.5f, 0.1f), C("0e2c44"));
                }
                EnvArt.Obj("VaultRibs", ribs, root, Vector3.zero, 0, false).GetComponent<MeshRenderer>().sharedMaterial =
                    Mats.VertexBack(1);
                Label(root, "KEEP YOUR FINS TO YOURSELF", new Vector3(cx, 5.4f, -9.93f), 0, 0.42f, H("ffb070"), true);
                pv.TunnelSharks(new Vector3(cx, 5.35f, tz), 10.5f);
                Slab(root, "TunnelDeck", Rect.MinMaxRect(cx - 2.2f, -34f, cx + 2.2f, -9.8f), deck, ParkDeckC, ParkDeckB, C("e8743a"));
                Slab(root, "TunnelBack", Rect.MinMaxRect(-55.9f, -38.4f, -28.1f, -34.15f), deck, ParkDeckC, ParkDeckB, C("e8743a"));
                Slab(root, "TunnelFront", Rect.MinMaxRect(-55.9f, -9.8f, -31.95f, -4.7f), deck, ParkDeckC, ParkDeckB, C("e8743a"));
                Slab(root, "TunnelSide", Rect.MinMaxRect(-55.9f, -34.15f, -51.6f, -9.8f), deck, ParkDeckC, ParkDeckB, C("e8743a"));
                var mr = new MB();
                mr.Box(new Vector3(-54.2f, (deck - 0.3f) * 0.5f, tz), new Vector3(3.4f, deck - 0.3f, 24.2f), C("0e2c44"));
                mr.Box(new Vector3(-31.65f, 1.6f, tz), new Vector3(0.12f, 3.2f, 24.2f), C("0e2c44"));
                Shell(root, "TunnelMachines", mr);
                StairTower(root, "TunnelStairs", new Vector3(-28.15f, 0, -6.5f), 180, 1.75f, deck, 2, 1, ParkTread, ParkSteel, ParkChrome);
                RailPath(root, "TunRail", ParkChrome, glass, new Vector3(-55.8f, deck, -4.82f), new Vector3(-31.95f, deck, -4.82f));
                RailPath(root, "TunRail", ParkChrome, glass, new Vector3(-32.05f, deck, -6.5f), new Vector3(-32.05f, deck, -9.9f),
                    new Vector3(-32.4f, deck, -9.9f));
                RailPath(root, "TunRail", ParkChrome, glass, new Vector3(-32.3f, deck, -34.25f), new Vector3(-28.2f, deck, -34.25f));
                foreach (var px in new[] { -55.4f, -46.5f, -37.5f })
                {
                    var pm = new MB();
                    pm.Cylinder(Vector3.zero, deck - 0.3f, 0.17f, 0.17f, 12, ParkSteel);
                    EnvArt.Obj("TunnelPillar", pm, root, new Vector3(px, 0, -5.1f), 0);
                }
                // the jaws at the far end
                Jaws(root, new Vector3(cx, 0, -36.4f));
                PointLight(root, new Vector3(cx, 4.2f, -3f), H("ff9a5a"), 16, 4f);
                PointLight(root, new Vector3(cx, 2.2f, -16f), H("50b8f0"), 14, 2.2f);
                PointLight(root, new Vector3(cx, 2.2f, -28f), H("50b8f0"), 14, 2.2f);
                PointLight(root, new Vector3(cx, 9.4f, tz), H("a0dcff"), 26, 9f);
                info.visitSpots.AddRange(new[] { new Vector3(cx - 1f, 0, -14f), new Vector3(cx + 1f, 0, -20f),
                    new Vector3(cx - 0.8f, 0, -27f), new Vector3(cx, 0, -4.5f), new Vector3(cx + 5f, 0, -3f),
                    new Vector3(cx - 6f, 0, -3.4f) });
            }
        }

        /// <summary>Tank 3: the kelp cathedral.</summary>
        static void KelpCathedral(Transform root, LocInfo info, System.Random rng, System.Random r, ParkView pv, Material glass)
        {
            // ================================================== 3 KELP CATHEDRAL
            {
                var c = new Vector3(43f, 0, -1.6f);
                float deck = 0.028f * 10 + 12f - DeckDown;
                const float A0 = 100f, A1 = 440f, Ring = 8.6f;
                ParkTank(root, info, rng, "Kelp Cathedral", 10, new Vector3(0.72f, 1.2f, 0.72f), 2, c, 0, 0, FloorArt.Cobbles, 4, 12,
                    "Green Chromis", "Copperband Butterfly", "Green Chromis", "Yellow Tang", "Moorish Idol");
                var bas = new MB();
                bas.Cylinder(c, 0.05f, 9.6f, 9.6f, 48, C("2c5a50"));
                bas.Cylinder(c, 0.07f, 9.2f, 9.2f, 48, C("3c7a66"));
                EnvArt.Obj("KelpFloor", bas, root, Vector3.zero, 0, false);
                ArcDeck(root, "KelpRamp", c, 5.75f, 8.15f, A0, A1, 0.02f, deck, 84, 0.26f, C("b88a58"), C("5a3e28"));
                ArcDeck(root, "KelpRing", c, 5.5f, Ring, 80f, 368f, deck, deck, 64, 0.3f, C("b88a58"), C("5a3e28"));
                // rocks under the foot of the ramp, so nobody crawls under it
                var rk = new MB();
                for (int i = 0; i < 16; i++)
                {
                    float a = (A0 + 6f + i * 4.6f) * Mathf.Deg2Rad, y = deck * (6f + i * 4.6f) / (A1 - A0) - 0.3f;
                    if (y < 0.1f) continue;
                    for (int k = 0; k < 3; k++)
                        rk.Sphere(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (6.1f + k * 0.85f) + Vector3.up * y * 0.3f,
                            new Vector3(0.62f, y * 0.68f, 0.62f), i % 2 == 0 ? C("7a8a84") : C("64766e"), 6, 8);
                }
                Shell(root, "KelpRocks", rk);
                var wood = C("e6d2a4");
                Vector3[] Arc(float rr, float a0, float a1, float y0, float y1, int n)
                {
                    var p = new Vector3[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                        p[i] = c + new Vector3(Mathf.Cos(a) * rr, Mathf.Lerp(y0, y1, i / (float)n), Mathf.Sin(a) * rr);
                    }
                    return p;
                }
                RailPath(root, "KelpRail", wood, null, Arc(8.05f, A0, A1, 0.02f, deck, 34));
                RailPath(root, "KelpRail", wood, null, Arc(Ring - 0.1f, 80f, 368f, deck, deck, 28));
                // where the ring ends above the ramp
                var ed = new Vector3(Mathf.Cos(368f * Mathf.Deg2Rad), 0, Mathf.Sin(368f * Mathf.Deg2Rad));
                RailPath(root, "KelpRail", wood, null, c + ed * 5.55f + Vector3.up * deck, c + ed * (Ring - 0.1f) + Vector3.up * deck);
                // columns like trunks, a ribbed glass dome
                var cl = new MB();
                var cps = new List<Vector3>();
                float top = deck + 4.4f;
                for (int i = 0; i < 12; i++)
                {
                    float a = (15f + i * 30f) * Mathf.Deg2Rad;
                    cps.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 8.95f);
                }
                foreach (var p in cps)
                {
                    cl.Cylinder(p, top, 0.26f, 0.2f, 10, C("8a6a44"));
                    cl.Cylinder(p, 0.5f, 0.42f, 0.3f, 10, C("5a3e28"));
                }
                cl.Torus(c + Vector3.up * top, 8.95f, 0.26f, 60, 8, C("8a6a44"));
                for (int i = 0; i < 12; i++)
                {
                    float a = (15f + i * 30f) * Mathf.Deg2Rad;
                    var pth = new List<Vector3>();
                    var rd = new List<float>();
                    for (int k = 0; k <= 10; k++)
                    {
                        float e = k / 10f * Mathf.PI * 0.5f;
                        pth.Add(c + new Vector3(Mathf.Cos(a) * Mathf.Cos(e) * 8.95f, top + Mathf.Sin(e) * 5.2f,
                            Mathf.Sin(a) * Mathf.Cos(e) * 8.95f));
                        rd.Add(0.12f);
                    }
                    cl.Tube(pth, rd, 6, C("8a6a44"));
                }
                cl.Torus(c + Vector3.up * (top + 5.2f * Mathf.Sin(0.7f)), 8.95f * Mathf.Cos(0.7f), 0.09f, 48, 6, C("8a6a44"));
                cl.Sphere(c + Vector3.up * (top + 5.4f), 0.6f, C("ffd23f"), 8, 12);
                var cgo = EnvArt.Obj("KelpFrame", cl, root, Vector3.zero, 0, false);
                foreach (var p in cps)
                {
                    var bc = cgo.AddComponent<BoxCollider>();
                    bc.center = p + Vector3.up * top * 0.5f;
                    bc.size = new Vector3(0.5f, top, 0.5f);
                }
                var dome = new MB();
                var prof = new List<Vector2>();
                for (int k = 0; k <= 10; k++)
                {
                    float e = k / 10f * Mathf.PI * 0.5f;
                    prof.Add(new Vector2(Mathf.Cos(e) * 8.9f, top + Mathf.Sin(e) * 5.15f));
                }
                dome.Push(c);
                dome.Lathe(prof, 36, C("c8f0e0"));
                dome.Pop();
                Mats.MakeObj("KelpDome", dome.ToMesh("keldome"), glass, root, false);
                pv.Kelp(c, 4.4f, 0.028f * 10 + 0.9f, 12f * 0.92f, r);
                var sg = new MB();
                sg.RoundBox(new Vector3(0, 0, 0), new Vector3(8.4f, 1.5f, 0.14f), 0.06f, C("2c5a50"), 1);
                sg.Box(new Vector3(0, 0, -0.02f), new Vector3(8.6f, 1.7f, 0.1f), C("ffd23f"));
                var sgo = EnvArt.Obj("KelpSign", sg, root, c + new Vector3(0, 5.2f, 9.5f), 0, false);
                Label(sgo.transform, "KELP CATHEDRAL", new Vector3(0, 0, 0.085f), 0, 0.95f, H("e8ffd8"), true);
                info.visitSpots.AddRange(new[] { c + new Vector3(-11.5f, 0, 3f), c + new Vector3(3f, 0, 11.4f),
                    c + new Vector3(-6f, 0, 11.2f), c + new Vector3(12f, 0, 5f) });
            }
        }

        /// <summary>Tank 4: the splash arena.</summary>
        static void SplashArena(Transform root, LocInfo info, System.Random rng, System.Random r, ParkView pv)
        {
            // ================================================== 4 SPLASH ARENA
            {
                const float cx = 43f, tz = -31f;
                float deck = 0.028f * 10 + 6f - DeckDown;
                ParkTank(root, info, rng, "Splash Arena", 10, new Vector3(2.2f, 0.6f, 1.1f), 0, new Vector3(cx, 0, tz), 0, 0, 4, 3, 7,
                    "Spotted Eagle Ray", "Blue Tang", "Green Chromis", "Yellow Tang", "Spotted Eagle Ray");
                Color32 dk = C("86a9b6"), db = C("e0563a");
                Slab(root, "ArenaL", Rect.MinMaxRect(28.8f, -39.4f, 31.7f, -12.6f), deck, dk, db, C("ffd23f"));
                Slab(root, "ArenaR", Rect.MinMaxRect(54.3f, -39.4f, 57.1f, -12.6f), deck, dk, db, C("ffd23f"));
                Slab(root, "ArenaStage", Rect.MinMaxRect(31.7f, -39.4f, 54.3f, -36.78f), deck, dk, db, C("ffd23f"));
                var pp = new MB();
                var pls = new List<Vector3>();
                foreach (var x in new[] { 29.2f, 56.7f }) foreach (var z in new[] { -39f, -32f, -25f, -18f }) pls.Add(new Vector3(x, 0, z));
                foreach (var x in new[] { 36f, 43f, 50f }) pls.Add(new Vector3(x, 0, -39f));
                foreach (var p in pls) pp.Cylinder(p, deck - 0.3f, 0.2f, 0.2f, 10, C("f2f6f8"));
                var ppo = EnvArt.Obj("ArenaPosts", pp, root, Vector3.zero, 0, false);
                foreach (var p in pls)
                {
                    var bc = ppo.AddComponent<BoxCollider>();
                    bc.center = p + Vector3.up * deck * 0.5f;
                    bc.size = new Vector3(0.4f, deck, 0.4f);
                }
                // the grandstand: eight rows, two aisles, a passage through the middle at ground level
                const int Rows = 8;
                const float zf = -21.4f, dep = 1.1f;
                float rh = deck / Rows;
                var gs = new MB();
                var seat = new MB();
                var gcol = new GameObject("StandCol");
                gcol.transform.SetParent(root, false);
                void Block(float x0, float x1, float y0, float y1, float z0, float z1, Color32 col)
                {
                    var bc0 = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
                    var bs = new Vector3(x1 - x0, y1 - y0, z1 - z0);
                    gs.Box(bc0, bs, col);
                    var bc = gcol.AddComponent<BoxCollider>();
                    bc.center = bc0;
                    bc.size = bs;
                }
                float[] ais = { 35.2f, 50.8f };
                for (int k = 0; k < Rows; k++)
                {
                    float z0 = zf + k * dep, z1 = z0 + dep + (k == Rows - 1 ? 0.0f : 0.02f), yt = (k + 1) * rh;
                    var col = k % 2 == 0 ? C("a9b6bd") : C("98a6ae");
                    Block(31.7f, 41.2f, 0, yt, z0, z1, col);
                    Block(44.8f, 54.3f, 0, yt, z0, z1, col);
                    if (k >= 4) Block(41.2f, 44.8f, yt - 0.45f, yt, z0, z1, col);
                    if (k == Rows - 1) continue; // the top row is the walkway
                    for (float x = 32.1f; x < 54f; x += 0.62f)
                    {
                        if (Mathf.Abs(x - ais[0]) < 1.15f || Mathf.Abs(x - ais[1]) < 1.15f) continue;
                        if (k < 4 && x > 40.9f && x < 45.1f) continue;
                        var sc = ((int)((x + k * 1.9f) / 2.4f)) % 3;
                        var scc = sc == 0 ? C("2f94bc") : sc == 1 ? C("ffd23f") : C("f2f6f8");
                        seat.Box(new Vector3(x, yt + 0.2f, z0 + 0.72f), new Vector3(0.48f, 0.08f, 0.42f), scc);
                        seat.Box(new Vector3(x, yt + 0.42f, z0 + 0.95f), new Vector3(0.48f, 0.44f, 0.06f), scc);
                        seat.Box(new Vector3(x, yt + 0.09f, z0 + 0.74f), new Vector3(0.1f, 0.18f, 0.1f), ParkSteel);
                    }
                }
                // (the aisle steps end flush with the rows) EnvArt.Obj("Seats", seat, root, Vector3.zero, 0, false);
                EnvArt.Obj("Grandstand", gs, root, Vector3.zero, 0, false).GetComponent<MeshRenderer>().sharedMaterial = Mats.VertexBack(1);
                foreach (var ax in ais)
                {
                    // (as many steps as Stairs makes; it starts a row early, so no row pokes up through it)
                    int n = Mathf.RoundToInt(deck / 0.18f);
                    float tr = dep * Rows / n;
                    Stairs(root, "Aisle", new Vector3(ax, 0, zf - dep + tr), 0, 1.5f, deck, tr, C("ffd23f"), C("98a6ae"));
                }
                float zb = zf + dep * Rows;
                RailPath(root, "ArenaRail", ParkChrome, null, new Vector3(28.9f, deck, zb - 0.1f), new Vector3(57f, deck, zb - 0.1f),
                    new Vector3(57f, deck, -39.3f), new Vector3(28.9f, deck, -39.3f), new Vector3(28.9f, deck, zb - 0.1f));
                RailPath(root, "ArenaRail", ParkChrome, null, new Vector3(31.6f, deck, -13.9f), new Vector3(31.6f, deck, -25.3f));
                RailPath(root, "ArenaRail", ParkChrome, null, new Vector3(54.4f, deck, -13.9f), new Vector3(54.4f, deck, -25.3f));
                foreach (var gx in new[] { 41.25f, 44.75f })
                    RailPath(root, "ArenaRail", ParkChrome, null, new Vector3(gx, rh, zf + 0.05f),
                        new Vector3(gx, rh * 4f, zf + dep * 3.4f),
                        new Vector3(gx, rh * 4f, zf + dep * 4f));
                RailPath(root, "ArenaRail", ParkChrome, null, new Vector3(41.25f, rh * 5f, zf + dep * 4f + 0.06f),
                    new Vector3(44.75f, rh * 5f, zf + dep * 4f + 0.06f));
                // the back of the stand is the arena's front: a wall of waves
                {
                    var w = new MB();
                    var wp = new MB();
                    ParkWall(w, wp, new Vector3(54.3f, 0, zb), new Vector3(31.7f, 0, zb), deck - 0.35f,
                        new Vector3(54.3f - 43f, 3.6f, 3.2f));
                    Shell(root, "ArenaWall", w, false);
                    EnvArt.Obj("ArenaWaves", wp, root, Vector3.zero, 0, false);
                    FacadeSign(root, "SPLASH ARENA", new Vector3(43f, deck + 1.9f, zb + 0.5f), new Vector2(13.5f, 1.9f), C("e0563a"),
                        C("ffd23f"), Color.white, 1.5f, true);
                    var sp = new MB();
                    foreach (var sx in new[] { -5.6f, 5.6f })
                        sp.Cylinder(new Vector3(43f + sx, deck, zb + 0.4f), 1.2f, 0.09f, 0.09f, 8, ParkChrome);
                    EnvArt.Obj("SignPosts", sp, root, Vector3.zero, 0, false);
                }
                // sails over the seats
                {
                    var sl = new MB();
                    var mast = new MB();
                    for (int s = 0; s < 3; s++)
                    {
                        float sx = 35.5f + s * 7.5f;
                        sl.Grid(new Vector3(sx, 11.2f, -17.2f), new Vector2(7.6f, 11f), 10, 12, ParkWhite,
                            (x, z) => 0.05f * x * x - 0.035f * z * z + 0.12f * z,
                            (x, z) => Mathf.Abs(x) > 3.3f ? C("ffd23f")
                                : Mathf.Abs(Mathf.Repeat(x + 3.8f, 2.5f) - 1.25f) < 0.62f ? C("f6fafb")
                                : C("7ad0e4"));
                    }
                    foreach (var mx in new[] { 31.7f, 39.25f, 46.75f, 54.3f })
                    {
                        mast.Cylinder(new Vector3(mx, deck, zb - 0.25f), 7.2f, 0.13f, 0.09f, 8, ParkChrome);
                        mast.Tube(new[] { new Vector3(mx, deck + 7.1f, zb - 0.25f), new Vector3(mx, 11.1f, -22.6f) },
                            new[] { 0.05f, 0.05f }, 6, ParkChrome);
                    }
                    Mats.MakeObj("Sails", sl.ToMesh("sails"), Mats.VertexCullOff, root);
                    EnvArt.Obj("Masts", mast, root, Vector3.zero, 0, false);
                }
                // the stage: a scoreboard, a hoop, a ball on a string
                {
                    var bd = new MB();
                    bd.Box(new Vector3(cx, deck + 3.6f, -39.2f), new Vector3(9f, 3.4f, 0.24f), C("1c2a38"));
                    bd.Box(new Vector3(cx, deck + 3.6f, -39.06f), new Vector3(8.6f, 3.0f, 0.04f), G("0f5f92"));
                    foreach (var sx in new[] { -4f, 4f })
                        bd.Cylinder(new Vector3(cx + sx, deck, -39.25f), 5.2f, 0.12f, 0.12f, 8, ParkChrome);
                    foreach (var sx in new[] { -8.4f, 8.4f })
                    {
                        bd.Cylinder(new Vector3(cx + sx, deck, -37.3f), 6.4f, 0.09f, 0.09f, 8, ParkChrome);
                        bd.Tube(new[] { new Vector3(cx + sx, deck + 6.3f, -37.3f), new Vector3(cx + sx, deck + 6.3f, -31f) },
                            new[] { 0.07f, 0.07f }, 6, ParkChrome);
                    }
                    bd.Push(new Vector3(cx - 8.4f, deck + 4.4f, -31f), Quaternion.Euler(0, 0, 90));
                    bd.Torus(Vector3.zero, 1.25f, 0.09f, 28, 8, C("ff5a3a"));
                    bd.Pop();
                    bd.Tube(new[] { new Vector3(cx + 8.4f, deck + 6.3f, -31f), new Vector3(cx + 8.4f, deck + 4.1f, -31f) },
                        new[] { 0.02f, 0.02f }, 4, C("2a2a30"));
                    bd.Sphere(new Vector3(cx + 8.4f, deck + 3.6f, -31f), 0.55f, C("ff5a8a"), 8, 12);
                    EnvArt.Obj("Stage", bd, root, Vector3.zero, 0, false);
                    Label(root, "SPLASH ARENA", new Vector3(cx, deck + 4.35f, -39.0f), 0, 0.9f, Color.white, true);
                    Label(root, "SHOW: NOW · NEXT SHOW: ALSO NOW", new Vector3(cx, deck + 3.2f, -39.0f), 0, 0.42f, H("ffd23f"), true);
                    Label(root, "ROWS 1-4 WILL GET WET", new Vector3(cx, deck + 2.6f, -39.0f), 0, 0.36f, H("a8ecff"), true);
                }
                pv.Arena(new Vector3(cx, 0.028f * 10 + 6f * 0.92f, tz), 8.2f, 3.2f, zf, dep, rh, r);
                info.visitSpots.AddRange(new[] { new Vector3(36f, 0, -23.4f), new Vector3(43f, 0, -23.2f), new Vector3(49.5f, 0, -23.5f),
                    new Vector3(30.2f, 0, -20f) });
            }
        }

        /// <summary>Gate, tickets, rides, snacks and benches.</summary>
        static void SeaLifePlaza(Transform root, LocInfo info, System.Random r, ParkView pv, Rect lot)
        {
            // ================================================== the plaza
            Gate(root, new Vector3(0, 0, 28.2f));
            {
                var fence = new MB();
                var fg = new GameObject("FenceCol");
                fg.transform.SetParent(root, false);
                foreach (var sg in new[] { -1f, 1f })
                {
                    for (float x = 9.6f; x < 57f; x += 0.42f)
                        fence.Cylinder(new Vector3(sg * x, 0, 28.2f), 1.5f + 0.16f * Mathf.Sin(x * 0.9f), 0.03f, 0.03f, 5, ParkWhite);
                    var tp = new List<Vector3>();
                    var tr = new List<float>();
                    for (float x = 9.4f; x <= 57f; x += 0.7f)
                    {
                        tp.Add(new Vector3(sg * x, 1.42f + 0.16f * Mathf.Sin(x * 0.9f), 28.2f));
                        tr.Add(0.05f);
                    }
                    fence.Tube(tp, tr, 6, C("2f94bc"));
                    fence.Box(new Vector3(sg * 33.2f, 0.12f, 28.2f), new Vector3(47.6f, 0.24f, 0.3f), C("c8b898"));
                    var bc = fg.AddComponent<BoxCollider>();
                    bc.center = new Vector3(sg * 33.2f, 0.85f, 28.2f);
                    bc.size = new Vector3(47.6f, 1.7f, 0.2f);
                }
                EnvArt.Obj("ParkFence", fence, root, Vector3.zero, 0, false);
            }
            {
                // the fountain: a whale diving, water jets by ParkView
                var f = new MB();
                var fc = new Vector3(6.5f, 0, 13f);
                f.Cylinder(Vector3.zero, 0.6f, 4.4f, 4.3f, 40, C("e2d6be"));
                f.Cylinder(new Vector3(0, 0.6f, 0), 0.1f, 4.5f, 4.5f, 40, C("c8b898"));
                f.Cylinder(new Vector3(0, 0.1f, 0), 0.52f, 3.95f, 3.95f, 40, C("4ab8e0"));
                f.Push(new Vector3(0, 0.4f, 0));
                f.Tube(new[] { new Vector3(0, 0, -0.9f), new Vector3(0, 1.2f, -0.6f), new Vector3(0, 2.5f, 0),
                    new Vector3(0, 3.7f, 0.25f) }, new[] { 1.0f, 0.78f, 0.42f, 0.2f }, 14, C("3a6a94"));
                foreach (var sg in new[] { -1f, 1f })
                {
                    f.Push(new Vector3(0, 3.75f, 0.25f), Quaternion.Euler(0, 0, sg * -26f));
                    f.Sphere(new Vector3(sg * 1.25f, 0, 0), new Vector3(1.4f, 0.5f, 0.12f), C("3a6a94"), 8, 14);
                    f.Pop();
                }
                f.Pop();
                var fo = EnvArt.Obj("WhaleFountain", f, root, fc, 20, false);
                var bc = fo.AddComponent<CapsuleCollider>();
                bc.radius = 4.45f;
                bc.height = 9f;
                bc.center = new Vector3(0, 0.2f, 0);
                pv.Fountain(fc + Vector3.up * 0.65f, 3.4f);
            }
            pv.Carousel(new Vector3(-43f, 0, 17.5f));
            pv.Wheel(new Vector3(40f, 0, 21.5f), 9.2f);
            Kiosk(root, "FISH & CHIPS", new Vector3(-20f, 0, 21.5f), 160, C("2f94bc"), C("e8743a"), 0);
            Kiosk(root, "ICE SCREAM", new Vector3(-26.5f, 0, 21.8f), 175, C("f0a0b8"), C("f07a9a"), 1);
            Kiosk(root, "THE GIFT SHOAL", new Vector3(21f, 0, 5.2f), 0, C("ffd23f"), C("2f94bc"), 2);
            // tickets: Director Marlow stands behind the desk just inside the gate
            EnvArt.Obj("TicketDesk", EnvArt.Counter(3.2f, C("12608e"), C("e8eef2")), root, new Vector3(12.6f, 0.03f, 24.4f), 0);
            Label(root, "TICKETS & INFO", new Vector3(12.6f, 2.5f, 23.2f), 0, 0.4f, H("16324a"));
            {
                var u = new MB();
                u.Cylinder(Vector3.zero, 2.9f, 0.05f, 0.05f, 8, ParkChrome);
                for (int i = 0; i < 10; i++)
                {
                    float a0 = i * 36f * Mathf.Deg2Rad, a1 = (i + 1) * 36f * Mathf.Deg2Rad;
                    u.QuadFace(new Vector3(0, 3.5f, 0), new Vector3(0, 3.5f, 0),
                        new Vector3(Mathf.Cos(a1) * 2.1f, 2.75f, Mathf.Sin(a1) * 2.1f),
                        new Vector3(Mathf.Cos(a0) * 2.1f, 2.75f, Mathf.Sin(a0) * 2.1f), i % 2 == 0 ? C("e0563a")
                            : ParkWhite, true);
                }
                EnvArt.Obj("TicketShade", u, root, new Vector3(12.6f, 0, 22.4f), 0, false);
                // the park map
                var m = new MB();
                foreach (var sx in new[] { -1.3f, 1.3f }) m.Cylinder(new Vector3(sx, 0, 0), 2.7f, 0.06f, 0.06f, 8, C("8a6a44"));
                m.RoundBox(new Vector3(0, 1.75f, 0), new Vector3(2.9f, 1.8f, 0.1f), 0.04f, C("f4ecd2"), 1);
                m.Box(new Vector3(0, 1.75f, 0.055f), new Vector3(2.6f, 1.5f, 0.02f), C("a8dcb0"));
                void Pl(float x, float y, float w, float h, Color32 c) =>
                    m.Box(new Vector3(x, 1.75f + y, 0.07f), new Vector3(w, h, 0.02f), c);
                Pl(0, 0.35f, 0.95f, 0.6f, C("2f94bc"));
                Pl(-0.85f, 0.35f, 0.5f, 0.6f, C("e8743a"));
                Pl(0.85f, 0.45f, 0.5f, 0.34f, C("e0563a"));
                Pl(0.85f, 0.05f, 0.3f, 0.3f, C("3c7a66"));
                Pl(0, -0.35f, 2.4f, 0.4f, C("e6d8bc"));
                Pl(0, -0.62f, 0.5f, 0.1f, C("ffd23f"));
                EnvArt.Obj("ParkMap", m, root, new Vector3(-12.5f, 0.03f, 24.8f), 0);
                Label(root, "PARK MAP: YOU ARE WET", new Vector3(-12.5f, 2.9f, 24.9f), 0, 0.26f, H("16324a"));
            }
            foreach (var (bx, bz, by) in new[] { (-14f, 15f, 0f), (-9f, 6.6f, 0f), (15f, 9.8f, 200f), (-33f, 10.8f, 0f), (27.5f, 17f, 90f),
                (-31f, 21f, 180f) })
                EnvArt.Obj("Bench", HouseArt.Bench(C("2f94bc")), root, new Vector3(bx, 0.03f, bz), by);
            foreach (var px in new[] { -53f, -36f, -30f, -17f, 17.5f, 26f, 31f, 52f }) PalmTree(root, new Vector3(px, 0, 26.2f), r);
            foreach (var (px, pz) in new[] { (-20.5f, 5.4f), (20.6f + 6.2f, 5.6f), (-54f, 6.5f), (-30f, 5.2f), (54.5f, 11.5f), (-14f, 11f),
                (28.6f, 12.4f) })
                PalmTree(root, new Vector3(px, 0, pz), r, 1.0f);
            foreach (var (px, pz) in new[] { (-11.2f, 4.6f), (18.2f, 4.2f), (-23.5f, 4.6f), (-50f, 4.4f), (-34.6f, 4.4f) })
            {
                var pl = HouseArt.Planter(r, C("2f94bc"));
                EnvArt.Obj("Planter", pl, root, new Vector3(px, 0.03f, pz), 0);
            }
            foreach (var lx in new[] { -46f, -28f, -8.8f, 14.6f, 33f, 47f })
                EnvArt.Obj("ParkLight", HouseArt.StreetLight(false), root, new Vector3(lx, 0, lx < -40f || lx > 40f ? 10.5f : 8.2f),
                    lx < 0 ? 90 : -90, false);
            {
                // flags along the way in
                Color32[] fcs = { C("e0563a"), C("ffd23f"), C("2f94bc"), C("3cb488"), C("f07a9a") };
                for (int i = 0; i < 5; i++) foreach (var sg in new[] { -1f, 1f })
                    pv.Flag(new Vector3(sg * (10.6f + i * 9.4f), 0, 30.2f), fcs[(i + (sg > 0 ? 2 : 0)) % 5]);
                var bs = new MB();
                TownArt.BusStop(bs, Vector3.zero, 0);
                var bso = EnvArt.Obj("ParkBus", bs, root, new Vector3(8.5f, 0, lot.yMax - 2.4f), 0, false);
                var bc = bso.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 1.2f, -0.6f);
                bc.size = new Vector3(3f, 2.4f, 0.3f);
                var cars = new MB();
                Color32[] cc = { C("d8484a"), C("4a8ad8"), C("f0c040"), C("58b878"), C("e8e8ee") };
                var co = new GameObject("ParkedCars");
                co.transform.SetParent(root, false);
                int ci = 0;
                foreach (var i in new[] { 0, 2, 3, 5, 6 })
                {
                    float x = 15.6f + i * 3.2f;
                    int style = r.Next(4);
                    cars.Push(new Vector3(x, 0.015f, 35.2f), Quaternion.Euler(0, 180, 0));
                    TownArt.Car(cars, cc[ci++ % 5], style);
                    cars.Pop();
                    var b = co.AddComponent<BoxCollider>();
                    b.center = new Vector3(x, 0.8f, 35.2f);
                    b.size = new Vector3(1.9f, 1.6f, TownArt.CarLength(style));
                }
                EnvArt.Obj("ParkedCarsMesh", cars, root, Vector3.zero, 0, false);
            }
            info.visitSpots.AddRange(new[] { new Vector3(-6f, 0, 20f), new Vector3(1f, 0, 18.4f), new Vector3(-18.6f, 0, 17.6f),
                new Vector3(-35.5f, 0, 14f), new Vector3(-42f, 0, 10f), new Vector3(15f, 0, 17f), new Vector3(33f, 0, 14.5f),
                new Vector3(21f, 0, 9.4f) });
        }

        static void SeaLifeCrew(Transform root, LocInfo info)
        {
            // ================================================== the crew
            info.van = new Vector3(-17f, 0, 36.4f);
            info.vanYaw = 90;
            treeKeepOut.Add(Rect.MinMaxRect(-30f, 31f, -10f, 42f));
            Van(root, info.van, info.vanYaw);
            Spawns(info, new Vector3(0, 0.08f, 31.4f), 180);
            info.trashPos = new Vector3(-9.6f, 0, 31.4f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            info.customerPos = new Vector3(12.6f, 0, 23.1f);
            info.customerYaw = 0;
            info.customerLook = 19;
            info.driveArea = Rect.MinMaxRect(-56f, 30f, 56f, 53f);
            info.visitors = 14;
            info.music = 4;
        }

        // ------------------------------------------------------------------ set pieces
        /// <summary>A glass lift: shaft, cabin (moved by ParkView) and its buttons.</summary>
        static void Lift(Transform root, LocInfo info, Material glass, Vector3 at, float rise, float yawDown, float yawUp, Color32 steel,
            Color32 chrome)
        {
            const float S = 2.5f, H2 = S * 0.5f;
            int id = info.lifts.Count;
            var sh = new MB();
            float topY = rise + 3.1f;
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                sh.Box(at + new Vector3(sx * H2, topY * 0.5f, sz * H2), new Vector3(0.12f, topY, 0.12f), chrome);
            for (float y = 3.0f; y < topY; y += 2.6f)
            {
                foreach (var sz in new[] { -1f, 1f }) sh.Box(at + new Vector3(0, y, sz * H2), new Vector3(S, 0.08f, 0.08f), chrome);
                foreach (var sx in new[] { -1f, 1f }) sh.Box(at + new Vector3(sx * H2, y, 0), new Vector3(0.08f, 0.08f, S), chrome);
            }
            sh.Box(at + new Vector3(0, topY + 0.1f, 0), new Vector3(S + 0.3f, 0.3f, S + 0.3f), steel);
            sh.Box(at + new Vector3(0, 0.02f, 0), new Vector3(S, 0.04f, S), steel);
            EnvArt.Obj("LiftShaft", sh, root, Vector3.zero, 0, false);
            var gl = new MB();
            var cols = new GameObject("LiftCol") { layer = Layers.PlayerBlock };
            cols.transform.SetParent(root, false);
            var spot = new LiftSpot { pos = at, rise = rise };
            foreach (var yw in new[] { 0f, 90f, 180f, 270f })
            {
                var o = Quaternion.Euler(0, yw, 0) * Vector3.forward;
                var sd = new Vector3(o.z, 0, -o.x) * H2;
                bool dn = Mathf.Abs(Mathf.DeltaAngle(yw, yawDown)) < 1f, up = Mathf.Abs(Mathf.DeltaAngle(yw, yawUp)) < 1f;
                float y0 = dn ? 2.3f : 0f, y1 = up ? rise : topY;
                void Pane(float a, float b)
                {
                    var c = at + o * H2;
                    gl.QuadFace(c - sd + Vector3.up * a, c + sd + Vector3.up * a, c + sd + Vector3.up * b, c - sd + Vector3.up * b,
                        C("bfe8f4"), true);
                }
                Pane(y0, y1);
                if (up) Pane(rise + 2.3f, topY);
                BoxCollider Box(float a, float b)
                {
                    var bc = cols.AddComponent<BoxCollider>();
                    bc.center = at + o * H2 + Vector3.up * (a + b) * 0.5f;
                    bc.size = new Vector3(Mathf.Abs(sd.x) * 2f + Mathf.Abs(o.x) * 0.1f, b - a,
                        Mathf.Abs(sd.z) * 2f + Mathf.Abs(o.z) * 0.1f);
                    return bc;
                }
                Box(y0, y1);
                if (up) Box(rise + 2.3f, topY);
                if (dn) spot.gateDown = Box(0, 2.3f);
                if (up) spot.gateUp = Box(rise, rise + 2.3f);
            }
            Mats.MakeObj("LiftGlass", gl.ToMesh("liftglass"), glass, root, false);
            // the cabin: floor, ceiling with a light, a brass rail; the button panel is part of it
            var cb = new MB();
            const float W = S - 0.3f;
            cb.Box(new Vector3(0, -0.06f, 0), new Vector3(W, 0.12f, W), C("4c8ca4"));
            cb.Box(new Vector3(0, -0.02f, 0), new Vector3(W + 0.06f, 0.05f, W + 0.06f), chrome);
            cb.Box(new Vector3(0, 2.5f, 0), new Vector3(W, 0.12f, W), C("1c3a50"));
            cb.Box(new Vector3(0, 2.43f, 0), new Vector3(W * 0.6f, 0.03f, W * 0.6f), G("e8faff"));
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                cb.Cylinder(new Vector3(sx * (W * 0.5f - 0.05f), 0, sz * (W * 0.5f - 0.05f)), 2.45f, 0.035f, 0.035f, 8, C("ffd23f"));
            var car = EnvArt.Obj("LiftCar", cb, root, at + Vector3.up * 0.06f, 0, false);
            var fb = car.AddComponent<BoxCollider>();
            fb.center = new Vector3(0, -0.06f, 0);
            fb.size = new Vector3(W + 0.1f, 0.12f, W + 0.1f);
            spot.car = car.transform;
            void Button(Transform parent, Vector3 p, float yaw, int kind, string text)
            {
                var b = new MB();
                b.RoundBox(Vector3.zero, new Vector3(0.24f, 0.42f, 0.07f), 0.02f, C("2a3a48"), 1);
                if (kind != 1) b.Cone(new Vector3(0, 0.04f, 0.04f), 0.09f, 0.055f, 4, G("60ff9a"));
                if (kind != 0) b.Cone(new Vector3(0, -0.05f, 0.04f), -0.09f, 0.055f, 4, G("ffb040"));
                var go = EnvArt.Obj("LiftButton", b, parent, p, yaw);
                go.layer = Layers.Interact;
                var it = go.AddComponent<Interact>();
                it.kind = IK.Lift;
                it.id = id * 4 + kind;
                go.GetComponent<BoxCollider>().size = new Vector3(0.4f, 0.6f, 0.3f);
                if (text != null) Label(go.transform, text, new Vector3(0, 0.34f, 0.02f), 0, 0.13f, Color.white);
            }
            var fw = Quaternion.Euler(0, yawDown, 0) * Vector3.forward;
            var fs = new Vector3(fw.z, 0, -fw.x);
            var uw = Quaternion.Euler(0, yawUp, 0) * Vector3.forward;
            var us = new Vector3(uw.z, 0, -uw.x);
            Button(root, at + fw * (H2 + 0.08f) + fs * (H2 + 0.06f) + Vector3.up * 1.25f, yawDown, 0, "LIFT TO THE TOP");
            Button(root, at + uw * (H2 + 0.08f) + us * (H2 + 0.0f) + Vector3.up * (rise + 1.25f), yawUp, 1, "LIFT DOWN");
            Button(car.transform, -fw * (W * 0.5f - 0.06f) + Vector3.up * 1.2f, yawDown, 2, null);
            info.lifts.Add(spot);
        }

        /// <summary>The park gate: two towers in stripes, a shell between them, turnstiles.</summary>
        static void Gate(Transform root, Vector3 at)
        {
            var mb = new MB();
            Color32 white = C("f2f6f8"), teal = C("2f94bc"), gold = C("ffd23f");
            var go = new GameObject("GateCol");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            foreach (var sg in new[] { -1f, 1f })
            {
                float x = sg * 7.8f;
                for (int i = 0; i < 7; i++)
                    mb.Cylinder(new Vector3(x, i * 1.15f, 0), 1.15f, 1.5f - i * 0.05f, 1.45f - i * 0.05f, 20, i % 2 == 0 ? white : teal);
                mb.Cylinder(new Vector3(x, 8.05f, 0), 0.3f, 1.5f, 1.5f, 20, gold);
                mb.Cone(new Vector3(x, 8.35f, 0), 2.6f, 1.45f, 20, C("e0563a"));
                mb.Sphere(new Vector3(x, 11.0f, 0), 0.3f, gold, 8, 10);
                for (int w = 0; w < 3; w++)
                    mb.Sphere(new Vector3(x, 2.4f + w * 2.2f, 1.36f - w * 0.09f), new Vector3(0.36f, 0.36f, 0.1f), G("ffe9a0"), 8, 12);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(x, 4f, 0);
                bc.size = new Vector3(2.7f, 8f, 2.7f);
            }
            // the arch: a scallop shell with the name across it
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(168f, 12f, i / 10f) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                mb.Tube(new[] { new Vector3(0, 6.4f, 0), new Vector3(0, 6.4f, 0) + d * 2.0f, new Vector3(0, 6.4f, 0) + d * 3.9f },
                    new[] { 0.22f, 0.42f, 0.62f }, 10, i % 2 == 0 ? C("ffb8a0") : C("ffd8c4"));
            }
            mb.RoundBox(new Vector3(0, 6.3f, 0.2f), new Vector3(13.2f, 2.0f, 0.7f), 0.12f, C("12608e"), 2);
            mb.Box(new Vector3(0, 7.34f, 0.2f), new Vector3(13.3f, 0.14f, 0.8f), gold);
            mb.Box(new Vector3(0, 5.26f, 0.2f), new Vector3(13.3f, 0.14f, 0.8f), gold);
            for (int i = 0; i < 16; i++) mb.Sphere(new Vector3(-6.2f + i * 0.826f, 7.05f, 0.58f), 0.09f, G("fff2b0"), 6, 8);
            // turnstiles
            for (int i = 0; i < 5; i++)
            {
                float x = -4.6f + i * 2.3f;
                mb.RoundBox(new Vector3(x, 0.55f, 0), new Vector3(0.34f, 1.1f, 1.5f), 0.05f, teal, 1);
                mb.Box(new Vector3(x, 1.12f, 0), new Vector3(0.38f, 0.05f, 1.54f), white);
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(x, 0.57f, 0);
                bc.size = new Vector3(0.36f, 1.14f, 1.52f);
            }
            var g = EnvArt.Obj("Gate", mb, root, at, 0, false);
            Label(g.transform, "SEA LIFE BAY", new Vector3(0, 6.55f, 0.58f), 0, 1.15f, Color.white, true);
            Label(g.transform, "O C E A N   P A R K", new Vector3(0, 5.72f, 0.58f), 0, 0.5f, H("ffd23f"), true);
            Label(g.transform, "SEE YOU LATER, NAVIGATOR", new Vector3(0, 6.3f, -0.17f), 180, 0.7f, Color.white, true);
        }

        /// <summary>A cartoon octopus sprawled over the main hall's roof and down its front.</summary>
        static void Octopus(Transform root, Vector3 at)
        {
            var mb = new MB();
            Color32 skin = C("f0703c"), dark = C("d8562a"), suck = C("ffd0b0");
            mb.Sphere(new Vector3(0, 3.6f, -1.6f), new Vector3(3.7f, 4.2f, 3.6f), skin, 14, 20);
            mb.Sphere(new Vector3(0, 1.0f, -0.6f), new Vector3(3.2f, 1.8f, 3.0f), skin, 10, 18);
            foreach (var sg in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(sg * 1.35f, 2.9f, 1.5f), 0.95f, C("ffffff"), 10, 14);
                mb.Sphere(new Vector3(sg * 1.25f, 2.85f, 2.25f), new Vector3(0.45f, 0.52f, 0.24f), C("1a1a22"), 8, 12);
                mb.Sphere(new Vector3(sg * 1.05f, 3.1f, 2.44f), 0.13f, C("ffffff"), 6, 8);
            }
            mb.Push(new Vector3(0, 1.35f, 2.1f), Quaternion.Euler(-90, 0, 0));
            mb.Torus(Vector3.zero, 0.75f, 0.13f, 16, 6, dark, 0.5f);
            mb.Pop();
            foreach (var sp in new[] { new Vector3(-1.8f, 6.2f, -0.6f), new Vector3(1.4f, 6.8f, -1.2f), new Vector3(2.7f, 5.0f, 0.2f),
                new Vector3(-0.4f, 7.4f, -1.8f) })
                mb.Sphere(sp, new Vector3(0.5f, 0.35f, 0.5f), dark, 6, 8);
            // arms: (reach sideways, how far down the front, curl)
            var arms = new[] { (-9.0f, -4.4f, 1f), (-5.2f, -7.4f, -1f), (-1.8f, -5.0f, 1f), (2.4f, -8.4f, -1f), (6.0f, -5.4f, 1f),
                (-11.5f, 0.6f, -1f), (7.2f, 0.4f, 1f) };
            foreach (var (rx, ry, cu) in arms)
            {
                var p = new List<Vector3>();
                var rd = new List<float>();
                int n = 18;
                bool front = ry < 0;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    Vector3 q;
                    if (front)
                    {
                        float x = Mathf.Lerp(rx * 0.25f, rx, Mathf.SmoothStep(0, 1, t)),
                            z = Mathf.Lerp(0.6f, 5.0f, Mathf.Clamp01(t * 2.6f)),
                            y = t < 0.36f ? Mathf.Lerp(0.8f, 0.7f, t / 0.36f) + 0.9f * Mathf.Sin(t / 0.36f * Mathf.PI)
                                : Mathf.Lerp(0.7f, ry, (t - 0.36f) / 0.64f);
                        q = new Vector3(x + 0.8f * cu * Mathf.Sin(t * 9f) * t, y, z);
                        if (t > 0.8f)
                        {
                            float e = (t - 0.8f) / 0.2f * 4.4f;
                            q += new Vector3(cu * (1f - Mathf.Cos(e)) * 0.7f, Mathf.Sin(e) * 0.55f, 0);
                        }
                    }
                    else q = new Vector3(Mathf.Lerp(rx * 0.2f, rx, t),
                        0.6f + 1.0f * Mathf.Abs(Mathf.Sin(t * 7f)) * (1f - t * 0.4f), -1.2f + Mathf.Sin(t * 5f) * 1.6f * cu);
                    p.Add(q);
                    rd.Add(Mathf.Lerp(0.85f, 0.14f, Mathf.Pow(t, 0.8f)));
                }
                mb.Tube(p, rd, 10, skin);
                for (int i = 6; i < n; i++) if (front)
                    mb.Sphere(p[i] + new Vector3(0, 0, rd[i] * 0.86f), new Vector3(rd[i] * 0.42f, rd[i] * 0.42f, rd[i] * 0.24f), suck, 5,
                        8);
            }
            EnvArt.Obj("Octopus", mb, root, at, 0, false);
        }

        /// <summary>The way into the shark tunnel leads through a mouth.</summary>
        static void SharkMouth(Transform root, Vector3 at)
        {
            var mb = new MB();
            Color32 skin = C("5a7a94"), gum = C("d8586a"), tooth = C("fbfbf2");
            const float RX = 5.9f, RY = 6.9f;
            var o0 = new List<Vector3>();
            var o1 = new List<Vector3>();
            var o2 = new List<Vector3>();
            var cs = new List<Color32>();
            var cg = new List<Color32>();
            for (int i = 0; i <= 28; i++)
            {
                float a = Mathf.PI * i / 28f;
                var d = new Vector3(Mathf.Cos(a) * RX, Mathf.Sin(a) * RY, 0);
                o0.Add(d * 1.16f + Vector3.up * 0.02f);
                o1.Add(new Vector3(d.x, d.y, 1.0f));
                o2.Add(d * 0.93f);
                cs.Add(skin);
                cg.Add(gum);
            }
            mb.Strip(o0, o1, cs, cs);
            mb.Strip(o1, o2, cg, cg);
            for (int i = 1; i < 17; i++)
            {
                float a = Mathf.PI * i / 17f;
                var p = new Vector3(Mathf.Cos(a) * RX * 0.95f, Mathf.Sin(a) * RY * 0.95f, 0.62f);
                var inw = new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0.12f).normalized;
                mb.Push(p, Quaternion.FromToRotation(Vector3.up, inw));
                mb.Cone(Vector3.zero, 0.95f, 0.34f, 4, tooth);
                mb.Pop();
            }
            foreach (var sg in new[] { -1f, 1f })
            {
                mb.Sphere(new Vector3(sg * 4.9f, 7.6f, 0.7f), new Vector3(0.62f, 0.62f, 0.4f), C("ffffff"), 10, 14);
                mb.Sphere(new Vector3(sg * 4.8f, 7.55f, 1.0f), new Vector3(0.3f, 0.36f, 0.16f), C("1a1a22"), 8, 12);
                mb.Box(new Vector3(sg * 4.9f, 8.15f, 0.9f), new Vector3(1.5f, 0.2f, 0.3f), Mats.Shade(skin, 0.7f));
            }
            EnvArt.Obj("SharkMouth", mb, root, at, 0, false);
        }

        /// <summary>Megalodon jaws to stand in for a photo.</summary>
        static void Jaws(Transform root, Vector3 at)
        {
            var mb = new MB();
            Color32 bone = C("e8dcc0"), tooth = C("fbfbf2");
            mb.Push(new Vector3(0, 1.5f, 0), Quaternion.Euler(90, 0, 0));
            mb.Torus(Vector3.zero, 1.35f, 0.17f, 28, 8, bone);
            mb.Pop();
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                mb.Push(new Vector3(0, 1.5f, 0.05f) + d * 1.25f,
                    Quaternion.FromToRotation(Vector3.up, (-d + Vector3.forward * 0.25f).normalized));
                mb.Cone(Vector3.zero, 0.3f, 0.09f, 4, tooth);
                mb.Pop();
            }
            mb.Box(new Vector3(0, 0.05f, 0), new Vector3(3.2f, 0.1f, 1.0f), C("5a3e28"));
            EnvArt.Obj("Jaws", mb, root, at, 0, false);
            Label(root, "MEGALODON (EXTINCT, WE HOPE)", at + new Vector3(0, 3.25f, 0), 0, 0.24f, H("ffe0b0"));
        }

        static void Whale(Transform root, Vector3 at, float s)
        {
            var wh = new MB();
            Color32 skin = C("4a6a8a"), belly = C("c8d4dc");
            wh.Push(at, Quaternion.Euler(0, 105, -4), Vector3.one * s);
            wh.Sphere(Vector3.zero, new Vector3(1.5f, 1.25f, 4.2f), skin, 12, 18);
            wh.Sphere(new Vector3(0, -0.35f, 0.6f), new Vector3(1.3f, 0.95f, 3.4f), belly, 10, 16);
            wh.Sphere(new Vector3(0, 0.1f, -4.0f), new Vector3(0.72f, 0.6f, 1.9f), skin, 8, 12);
            foreach (var sg in new[] { -1f, 1f })
            {
                wh.Push(new Vector3(sg * 0.85f, 0.15f, -5.85f), Quaternion.Euler(0, sg * 20f, 0));
                wh.Sphere(Vector3.zero, new Vector3(1.0f, 0.08f, 0.5f), skin, 6, 10);
                wh.Pop();
                wh.Push(new Vector3(sg * 1.3f, -0.55f, 1.4f), Quaternion.Euler(0, sg * -25f, sg * -30f));
                wh.Sphere(new Vector3(sg * 0.9f, 0, 0), new Vector3(1.2f, 0.07f, 0.4f), skin, 6, 10);
                wh.Pop();
                wh.Sphere(new Vector3(sg * 1.06f, 0.08f, 2.85f), 0.12f, C("1a1a22"), 6, 8);
                wh.Cylinder(new Vector3(0, 0.9f, sg * 2.2f), 1.6f, 0.012f, 0.012f, 4, C("2a2a30"));
            }
            for (int k = -3; k <= 3; k++) wh.Box(new Vector3(k * 0.16f, -1.2f, 2.0f), new Vector3(0.04f, 0.05f, 2.0f), C("e8eef2"));
            wh.Pop();
            EnvArt.Obj("Whale", wh, root, Vector3.zero, 0, false);
        }
    }
}

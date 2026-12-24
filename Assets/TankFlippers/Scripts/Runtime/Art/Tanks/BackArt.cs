using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>One tank backdrop of the catalogue.</summary>
    public class BackDef
    {
        public string name, desc;
        public int price, level;
        /// <summary>A sculpted wall inside the tank (otherwise a painted poster behind the glass).</summary>
        public bool wall;
        /// <summary>Made in Blender for terrariums: the repeating relief (or the picture) in Resources/Terra. Null = an
        /// aquarium's.</summary>
        public string tile;

        public BackDef(string n, int price, int level, bool wall, string d, string tile = null)
        {
            name = n;
            this.price = price;
            this.level = level;
            this.wall = wall;
            desc = d;
            this.tile = tile;
        }
    }

    /// <summary>The tank backdrops: painted posters that hang behind the glass and sculpted walls that stand in the tank (rock,
    /// slate, roots, moss, living plants, a waterfall, falling sand, a reef, a wreck ...). See docs/BACKDROPS.md for what the
    /// real ones look like. Saved by position: new ones go at the END.</summary>
    public static partial class BackArt
    {
        public const int None = 0, Ocean = 1, Rocks = 2, Midnight = 3, Jungle = 4, Space = 5, Slate = 6, Basalt = 7, Canyon = 8, Lava = 9, Roots = 10,
            Forest = 11, Branches = 12, Bamboo = 13, Moss = 14, Plants = 15, Grass = 16, Waterfall = 17, SandFall = 18, Reef = 19,
            Kelp = 20,
            Mangrove = 21, Temple = 22, Wreck = 23, Ice = 24,
            // terrariums only (from `Land` on)
            Land = 25, Cork = 25, TreeFern = 26, Burrow = 27, Ledges = 28, Fig = 29, JungleWall = 30, Coconut = 31, LostCity = 32,
            Termite = 33, Pueblo = 34, DesertPic = 35, RainPic = 36,
            SavannaPic = 37,
            // for aquascapes: nothing but light, or nothing at all
            LightScreen = 38, TealFilm = 39, BlackFilm = 40;
        /// <summary>Is it made for terrariums?</summary>
        public static bool IsLand(int i) => i >= Land && i <= SavannaPic || i == BlackFilm;

        public static readonly BackDef[] All =
        {
            new BackDef("Clear", 0, 0, false, "No backdrop: you see the wall behind the tank."),
            new BackDef("Ocean Blue Poster", 18, 0, false, "Open water with sun rays, a far reef and a whale who got lost."),
            new BackDef("Rock Wall", 60, 1, true, "Boulders and crags with moss on the ledges. The classic."),
            new BackDef("Midnight Poster", 18, 0, false, "Black as the deep sea, with a few glowing specks. Makes colours pop."),
            new BackDef("Jungle Poster", 24, 0, false, "Layer on layer of painted leaves. Something is looking back at you."),
            new BackDef("Deep Space Poster", 28, 1, false, "Stars, a ringed planet and a very small UFO. Fish love astronomy."),
            new BackDef("Slate Stack", 75, 2, true, "Flat slate, piled up by hand. Mostly straight."),
            new BackDef("Basalt Cliff", 90, 3, true, "Six-sided pillars, straight out of a volcano. Nature did the measuring."),
            new BackDef("Red Canyon", 85, 2, true, "Striped sandstone, washed smooth by a river that has left since."),
            new BackDef("Lava Vent", 140, 6, true, "Glowing cracks and two chimneys. Not actually hot. We checked."),
            new BackDef("Root Wall", 80, 2, true, "The underside of a very old tree: roots, soil and a few mushrooms."),
            new BackDef("Flooded Forest", 120, 5, true, "Giant trunks standing in the water, like the Amazon in the rainy season."),
            new BackDef("Branch Tangle", 85, 3, true, "Driftwood branches growing over each other, tufted with moss."),
            new BackDef("Bamboo Grove", 70, 1, true, "Two rows of canes. Very calming. Pandas not included."),
            new BackDef("Moss Wall", 75, 2, true, "A living carpet, hung on the wall. Please do pet it."),
            new BackDef("Plant Wall", 110, 4, true, "Ferns, anubias and red stems, planted edge to edge."),
            new BackDef("Grass Bank", 80, 2, true, "A riverbank with daisies on top and a worm who lives in it."),
            new BackDef("Waterfall Cliff", 260, 7, true, "A cliff that climbs over the rim, with real water running down it."),
            new BackDef("Sand Falls", 220, 6, true, "Sand pours over the ledges, under water, all day long. Hypnotic."),
            new BackDef("Coral Reef", 180, 5, true, "Brain, staghorn, tubes, fans and anemones in every colour we had."),
            new BackDef("Kelp Forest", 110, 4, true, "Tall kelp swaying in front of green light. Starfish included."),
            new BackDef("Mangrove Roots", 100, 4, true, "Prop roots wading in the mud, with oysters on their knees."),
            new BackDef("Sunken Temple", 200, 7, true, "Lost city, found fish god. He has been waiting. He looks surprised."),
            new BackDef("Shipwreck Hull", 190, 6, true, "Half a ship. The other half is somebody else's backdrop."),
            new BackDef("Ice Cave", 160, 6, true, "Blue ice, icicles, and one fish who didn't leave in time."),
            new BackDef("Cork Bark Wall", 55, 0, true, "Slabs of real cork, pressed on by hand. Holds geckos of every weight class.", "TWCork"),
            new BackDef("Tree Fern Wall", 65, 1, true, "Shaggy fibre that drinks every drop. Orchids move in by themselves.", "TWTreeFern"),
            new BackDef("Clay Burrows", 80, 2, true, "A cross-section of the underground: tunnels, chambers and somebody's snack store.", "TWBurrow"),
            new BackDef("Sandstone Ledges", 75, 1, true, "Shelf after shelf of warm rock. Seats are taken by seniority.", "TWLedges"),
            new BackDef("Creeping Fig", 95, 3, true, "A green curtain that grew over the wall while nobody was looking.", "TWFig"),
            new BackDef("Jungle Wall", 130, 5, true, "Rock, roots and moss with things growing out of every crack.", "TWJungle"),
            new BackDef("Coconut Mat", 30, 0, true, "Smells of holidays. The cheapest wall a lizard can hang on to.", "TWCoco"),
            new BackDef("Lost City Wall", 190, 7, true, "Carved blocks with gecko faces. Archaeologists are upset, geckos are flattered.", "TWLost"),
            new BackDef("Termite Wall", 110, 4, true, "Red earth, a thousand little windows. Guided tours at night.", "TWTermite"),
            new BackDef("Pueblo Wall", 160, 6, true, "Tiny houses in a cliff, with ladders. The rent is reasonable.", "TWPueblo"),
            new BackDef("Desert Poster", 22, 0, false, "Dunes at sundown, with a very small caravan of beetles.", "TPDesert"),
            new BackDef("Rainforest Poster", 24, 0, false, "Mist, giant trees and a toucan who refused to pose.", "TPRainforest"),
            new BackDef("Savanna Poster", 22, 1, false, "One tree, one sun, a lot of grass. That's the savanna, that's the poster.", "TPSavanna"),
            new BackDef("Light Screen", 58, 2, false, "Frosted white with a glow from above. Makes any stone look like art."),
            new BackDef("Deep Teal Film", 26, 1, false, "Dark blue-green, getting darker. Greens jump right out of it."),
            new BackDef("Black Film", 20, 0, false, "Plain black for terrariums. The jungle does the rest."),
        };
        public static int Count => All.Length;

        /// <summary>Does it suit fresh / salt water? (roots, moss and meadows belong to rivers, reefs and wrecks to the sea)</summary>
        public static bool Fits(int i, Water w) => w == Water.Land || IsLand(i) ? w == Water.Land && IsLand(i)
            : i >= LightScreen ? true
            : w == Water.Salt ? i <= Space && i != Jungle || i == Slate || i == Basalt || i == Lava || i >= SandFall && i != Mangrove
            : i != Ocean && i != Reef && i != Kelp && i != Wreck && i != SandFall;

        public static BackDef Get(int i) => i >= 0 && i < All.Length ? All[i] : All[0];

        static Color32 C(string h) => Mats.C32(h);
        static Color32 Mix(Color32 a, Color32 b, float t) => Flora.Mix(a, b, t);

        /// <summary>What a built backdrop hands to its tank.</summary>
        public class Built
        {
            public GameObject root, wall;
            public BackWall w;
            public float inset;      // how far fish keep away from the back glass
            public Renderer[] skins; // everything of the wall that gets dirty
        }

        /// <summary>Puts backdrop `type` behind (poster) and into (wall) a tank. `line` = the back glass, left to right.</summary>
        public static Built Build(Transform parent, int type, List<Vector2> line, float y0, float height, float tankDepth, int seed, float bulge)
        {
            if (type <= 0 || type >= Count) return null;
            var b = new Built();
            b.root = new GameObject("Backdrop");
            b.root.transform.SetParent(parent, false);
            // the poster: a sheet just outside the glass, following its bends
            {
                var mb = new MB();
                float u = 0;
                var tex = Poster(type);
                float k = 1f / (height * 2f);
                var white = new Color32(255, 255, 255, 255);
                for (int i = 0; i < line.Count - 1; i++)
                {
                    var p0 = line[i];
                    var p1 = line[i + 1];
                    var d = (p1 - p0).normalized;
                    var o = new Vector2(d.y, -d.x) * 0.013f;
                    float len = (p1 - p0).magnitude;
                    var n = new Vector3(-d.y, 0, d.x);
                    int a = mb.Vert(new Vector3(p0.x + o.x, y0, p0.y + o.y), n, new Vector2(u * k, 0), white),
                        c = mb.Vert(new Vector3(p1.x + o.x, y0, p1.y + o.y), n, new Vector2((u + len) * k, 0), white);
                    int e = mb.Vert(new Vector3(p1.x + o.x, y0 + height, p1.y + o.y), n, new Vector2((u + len) * k, 1), white),
                        f = mb.Vert(new Vector3(p0.x + o.x, y0 + height, p0.y + o.y), n, new Vector2(u * k, 1), white);
                    mb.Quad(a, c, e, f);
                    u += len;
                }
                if (All[type].wall && All[type].tile != null) { } // (a terrarium's wall covers the glass from edge to edge)
                else Mats.MakeObj("Poster", mb.ToMesh("poster"), Mats.Lamplit(Mats.Toon(Color.white, tex, true, 0f, 0f, "poster"), 1.05f), b.root.transform, false);
            }
            if (!All[type].wall) return b;
            var w = new BackWall(line, y0, height, tankDepth, seed);
            b.w = w;
            Sculpt(w, type);
            var skins = new List<Renderer>();
            b.wall = Mats.MakeObj("BackWall", w.solid.ToMesh("backwall"), Mats.Lamplit(Mats.Toon(Color.white, w.skin, false, 0.05f, 0f, "backwall"), 1.05f), b.root.transform, true);
            b.wall.layer = Layers.Prop;
            skins.Add(b.wall.GetComponent<Renderer>());
            b.wall.AddComponent<MeshCollider>().sharedMesh = w.Hull();
            if (w.leaf.VertCount > 0)
            {
                var lf = Mats.MakeObj("BackLeaves", w.leaf.ToMesh("backleaf"), Flora.Leafy(w.swayAmp, w.q), b.root.transform, false);
                lf.layer = Layers.Prop;
                skins.Add(lf.GetComponent<Renderer>());
            }
            b.skins = skins.ToArray();
            BackLive.Attach(b);
            // how far the wall reaches into the inner box (a bulging back keeps most of it out of the fishes' way)
            b.inset = Mathf.Max(0f, w.maxD * w.reach - bulge);
            return b;
        }

        /// <summary>A small framed sample of a backdrop: the model you carry home from the shop, and its icon. Stands on its lower
        /// edge, facing +z.</summary>
        public static void Sample(MB mb, int type)
        {
            const float W = 0.44f, H = 0.28f, D = 0.075f;
            var def = Get(type);
            Color32 fr = C("e9e2d2"), frD = C("b7ab92");
            // the back board and the frame
            mb.RoundBox(new Vector3(0, H * 0.5f + 0.02f, -0.012f), new Vector3(W + 0.036f, H + 0.036f, 0.016f), 0.006f, frD, 1);
            float dd = def.wall ? D * 0.5f : 0.012f;
            foreach (int s in new[] { -1, 1 })
            {
                mb.RoundBox(new Vector3(s * (W * 0.5f + 0.01f), H * 0.5f + 0.02f, dd * 0.5f), new Vector3(0.02f, H + 0.04f, dd + 0.02f), 0.005f, fr, 1);
                mb.RoundBox(new Vector3(0, 0.02f + H * 0.5f + s * (H * 0.5f + 0.01f), dd * 0.5f), new Vector3(W + 0.04f, 0.02f, dd + 0.02f), 0.005f, fr, 1);
            }
            // the poster, painted on with vertex colours (a model has no texture)
            var px = PosterPixels(type, out int tw, out int th);
            const int nx = 64, ny = 40;
            int st = mb.VertCount;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = i / (float)nx * W / (H * 2f), v = j / (float)ny;
                    var c = px[Mathf.Clamp((int)(v * (th - 1)), 0, th - 1) * tw + ((int)(u * tw) % tw)];
                    mb.Vert(new Vector3((i / (float)nx - 0.5f) * W, 0.02f + v * H, -0.002f), Vector3.forward, Vector2.zero, c);
                }
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
            {
                int a = st + j * (nx + 1) + i;
                mb.Quad(a, a + 1, a + nx + 2, a + nx + 1);
            }
            if (!def.wall) return;
            var line = new List<Vector2> { new Vector2(-W * 0.5f, 0), new Vector2(W * 0.5f, 0) };
            var w = new BackWall(line, 0.02f, H, D / 0.24f, 5 + type * 3) { sample = true };
            Sculpt(w, type);
            mb.Append(w.solid.ToMesh("s"), Matrix4x4.identity, new Color32(255, 255, 255, 255));
            if (w.leaf.VertCount > 0)
            {
                var m = w.leaf.ToMesh("l");
                var cs = m.colors32;
                for (int i = 0; i < cs.Length; i++) cs[i].a = 255;
                m.colors32 = cs;
                mb.Append(m, Matrix4x4.identity, new Color32(255, 255, 255, 255));
            }
            foreach (var f in w.falls) f.Solid(mb);
        }
    }

    /// <summary>The space a backdrop wall is sculpted in: `u` runs along the back glass (0..L, left to right), `y` up from the
    /// glass bottom (0..H) and `d` out of the wall into the tank. Bent tanks (round, hexagon) need no special care.</summary>
    public sealed class BackWall
    {
        public readonly float L, H, y0;
        /// <summary>How big things are here: 1 in a 50 cm tall tank, 0.5 in a nano, 3 in the great hall.</summary>
        public readonly float q;
        /// <summary>The deepest the wall may stick out.</summary>
        public readonly float maxD;
        public readonly int seed;
        public readonly System.Random r;
        public readonly MB solid = new MB { keepFlush = true }, leaf = new MB { keepFlush = true };
        public readonly List<BackFall> falls = new List<BackFall>();
        /// <summary>Glowing spots where warm water rises (lava vents): u, y, depth.</summary>
        public readonly List<Vector3> vents = new List<Vector3>();
        public float swayAmp = 0.012f, reach = 0.75f;
        /// <summary>The picture on a wall made in Blender (its vertices are white then).</summary>
        public Texture skin;
        public bool sample;
        readonly Vector2[] ln;
        readonly float[] cum;
        // the sculpted surface
        float[,] D;
        float[] top;
        int nu, nv;

        public BackWall(List<Vector2> line, float y0, float height, float tankDepth, int seed)
        {
            this.y0 = y0;
            H = height;
            this.seed = seed;
            ln = line.ToArray();
            cum = new float[ln.Length];
            for (int i = 1; i < ln.Length; i++) cum[i] = cum[i - 1] + (ln[i] - ln[i - 1]).magnitude;
            L = cum[ln.Length - 1];
            maxD = Mathf.Clamp(tankDepth * 0.24f, 0.05f, 0.36f);
            q = Mathf.Clamp(Mathf.Min(Mathf.Min(H, L) / 0.5f, maxD / 0.07f), 0.5f, 3f);
            swayAmp *= q;
            r = new System.Random(seed);
        }

        void At(float u, out Vector2 p, out Vector2 dir)
        {
            u = Mathf.Clamp(u, 0, L);
            int s = 0;
            while (s < ln.Length - 2 && cum[s + 1] < u) s++;
            dir = (ln[s + 1] - ln[s]).normalized;
            p = ln[s] + dir * (u - cum[s]);
            // round the corners of a bent back, so neighbouring rows don't jump
            float w = Mathf.Min(0.06f * q, L * 0.2f);
            var d0 = dir;
            if (s > 0 && u - cum[s] < w) dir = Vector2.Lerp(((ln[s] - ln[s - 1]).normalized + d0) * 0.5f, d0, (u - cum[s]) / w).normalized;
            else if (s < ln.Length - 2 && cum[s + 1] - u < w) dir = Vector2.Lerp(((ln[s + 2] - ln[s + 1]).normalized + d0) * 0.5f, d0, (cum[s + 1] - u) / w).normalized;
        }

        /// <summary>Into the tank at u.</summary>
        public Vector3 In(float u) { At(u, out _, out var d); return new Vector3(-d.y, 0, d.x); }
        /// <summary>Along the wall at u.</summary>
        public Vector3 Along(float u) { At(u, out _, out var d); return new Vector3(d.x, 0, d.y); }
        public Quaternion Rot(float u) => Quaternion.LookRotation(In(u), Vector3.up);

        public Vector3 P(float u, float y, float d)
        {
            At(u, out var p, out var dir);
            return new Vector3(p.x - dir.y * (d + 0.005f), y0 + y, p.y + dir.x * (d + 0.005f));
        }

        public float R() => (float)r.NextDouble();
        public float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        /// <summary>Noise in feature sizes (`size` in metres of a 50 cm tank).</summary>
        public float N(float u, float y, float size, int k = 0, int oct = 3) => Tex.Fbm(u / (size * q) + 13f + k * 7f, y / (size * q) + 5f, seed + k, oct);

        /// <summary>Depth of the sculpted surface at (u, y), 0 above its top edge.</summary>
        public float Dep(float u, float y)
        {
            if (D == null) return 0;
            float fu = Mathf.Clamp01(u / L) * nu;
            int i = Mathf.Min(nu - 1, (int)fu);
            fu -= i;
            float t = Mathf.Lerp(top[i], top[i + 1], fu);
            if (y > t || t <= 0) return 0;
            float fy = Mathf.Clamp01(y / t) * nv;
            int j = Mathf.Min(nv - 1, (int)fy);
            fy -= j;
            return Mathf.Lerp(Mathf.Lerp(D[i, j], D[i + 1, j], fu), Mathf.Lerp(D[i, j + 1], D[i + 1, j + 1], fu), fy);
        }

        public float Top(float u)
        {
            if (top == null) return 0;
            float fu = Mathf.Clamp01(u / L) * nu;
            int i = Mathf.Min(nu - 1, (int)fu);
            return Mathf.Lerp(top[i], top[i + 1], fu - i);
        }

        /// <summary>The upper edge of the wall at x (tank space), as a height over the glass bottom.</summary>
        public float TopAtX(float x)
        {
            float best = 0, near = 9f;
            for (int i = 0; i <= 64; i++)
            {
                float u = L * i / 64f, d = Mathf.Abs(P(u, 0, 0).x - x);
                if (d < near) { near = d; best = Top(u); }
            }
            return best;
        }

        /// <summary>A point on the sculpted surface (or `lift` in front of it).</summary>
        public Vector3 On(float u, float y, float lift = 0f) => P(u, y, Dep(u, y) + lift);

        /// <summary>The surface normal at (u, y).</summary>
        public Vector3 Nrm(float u, float y)
        {
            float e = 0.02f * q;
            float du = (Dep(u + e, y) - Dep(u - e, y)) / (2 * e), dy = (Dep(u, Mathf.Min(y + e, Top(u) - 0.001f)) - Dep(u, Mathf.Max(0, y - e))) / (2 * e);
            return (In(u) - Along(u) * du - Vector3.up * dy).normalized;
        }

        /// <summary>The front-most z of the wall within `half` of x, between two heights.</summary>
        public float FrontZ(float x, float half, float ya, float yb)
        {
            float best = float.MinValue;
            int n = Mathf.Clamp(Mathf.CeilToInt(L / 0.012f), 40, 400);
            for (int i = 0; i <= n; i++)
            {
                float u = L * i / n;
                var p = P(u, 0, 0);
                if (Mathf.Abs(p.x - x) > half) continue;
                for (int j = 0; j <= 12; j++) best = Mathf.Max(best, On(u, Mathf.Lerp(ya, yb, j / 12f)).z);
            }
            return best > float.MinValue ? best : P(L * 0.5f, 0, 0).z;
        }

        /// <summary>The first ledge above y0 at u: a height where the wall faces up enough to stand on (-1 = none).</summary>
        public float Ledge(float u, float from, float to, float need = 0.4f)
        {
            float st = 0.012f * q;
            for (float y = from; y < to; y += st) if (Nrm(u, y).y > need && Dep(u, y) > maxD * 0.12f) return y;
            return -1;
        }

        /// <summary>A sculpted surface over the whole wall. `depth(u, y)` 0..1 of the deepest, `topAt(u)` its upper edge,
        /// `col(u, y, depth01, normal, hash)` the colour. `flat` = chiselled facets, otherwise smooth.</summary>
        public void Relief(Func<float, float, float> depth, Func<float, float> topAt, Func<float, float, float, Vector3, float, Color32> col, float cell, bool flat, Color32 back, float fade = 0.05f,
            float cellY = 0f)
        {
            nu = Mathf.Clamp(Mathf.RoundToInt(L / (cell * q)), 12, 170);
            float tm = 0;
            top = new float[nu + 1];
            for (int i = 0; i <= nu; i++) { top[i] = topAt(L * i / nu); tm = Mathf.Max(tm, top[i]); }
            nv = Mathf.Clamp(Mathf.RoundToInt(tm / ((cellY > 0 ? cellY : cell) * q)), 6, 110);
            D = new float[nu + 1, nv + 1];
            var V = new Vector3[nu + 1, nv + 1];
            var K = new float[nu + 1, nv + 1];
            float fe = Mathf.Max(0.02f, fade * q);
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = L * i / nu, y = top[i] * j / nv, k = Mathf.Clamp01(depth(u, y));
                    float ends = Mathf.SmoothStep(0.4f, 1f, Mathf.Clamp01(Mathf.Min(u, L - u) / fe)), tf = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((top[i] - y) / (fe * 0.8f)));
                    K[i, j] = k * tf;
                    D[i, j] = maxD * (0.06f + 0.94f * k) * ends * tf;
                    V[i, j] = P(u, y, D[i, j]);
                }
            Color32 Col(Vector3 m, float u, float y, float k, Vector3 n) => col(u, y, k, n, Tex.Hash(Mathf.RoundToInt(m.x * 400 + m.z * 130), Mathf.RoundToInt(m.y * 400), seed + 8));
            if (flat)
            {
                void F(int i0, int j0, int i1, int j1, int i2, int j2)
                {
                    Vector3 a = V[i0, j0], b = V[i1, j1], c = V[i2, j2];
                    var n = Vector3.Cross(b - a, c - a);
                    if (n.sqrMagnitude < 1e-14f) return;
                    n.Normalize();
                    var m = (a + b + c) / 3f;
                    float u = L * (i0 + i1 + i2) / 3f / nu;
                    var cc = Col(m, u, m.y - y0, (K[i0, j0] + K[i1, j1] + K[i2, j2]) / 3f, n);
                    int x = solid.Vert(a, n, Vector2.zero, cc), y = solid.Vert(b, n, Vector2.zero, cc), z = solid.Vert(c, n, Vector2.zero, cc);
                    solid.Tri(x, y, z);
                }
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        // (the splits alternate so the facets don't line up into stripes)
                        if (((i + j) & 1) == 0) { F(i, j, i + 1, j, i + 1, j + 1); F(i, j, i + 1, j + 1, i, j + 1); }
                        else { F(i, j, i + 1, j, i, j + 1); F(i + 1, j, i + 1, j + 1, i, j + 1); }
                    }
            }
            else
            {
                int st = solid.VertCount;
                for (int i = 0; i <= nu; i++)
                    for (int j = 0; j <= nv; j++)
                    {
                        var du = V[Mathf.Min(nu, i + 1), j] - V[Mathf.Max(0, i - 1), j];
                        var dv = V[i, Mathf.Min(nv, j + 1)] - V[i, Mathf.Max(0, j - 1)];
                        var n = Vector3.Cross(du, dv).normalized;
                        if (n.sqrMagnitude < 0.5f) n = In(L * i / nu);
                        solid.Vert(V[i, j], n, Vector2.zero, Col(V[i, j], L * i / nu, V[i, j].y - y0, K[i, j], n));
                    }
                for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++)
                {
                    int a = st + i * (nv + 1) + j, b = a + nv + 1;
                    solid.Quad(a, b, b + 1, a + 1);
                }
            }
            // end caps against the side glass, and a slab on the back so it looks solid from behind and above
            for (int e = 0; e < 2; e++)
            {
                int i = e == 0 ? 0 : nu;
                float u = e == 0 ? 0 : L;
                var n = Along(u) * (e == 0 ? -1f : 1f);
                for (int j = 0; j < nv; j++) Quad(solid, P(u, V[i, j].y - y0, -0.004f), V[i, j], V[i, j + 1], P(u, V[i, j + 1].y - y0, -0.004f), n, back);
            }
            for (int i = 0; i < nu; i++)
            {
                float u0 = L * i / nu, u1 = L * (i + 1) / nu;
                Quad(solid, P(u0, 0, -0.003f), P(u1, 0, -0.003f), P(u1, top[i + 1], -0.003f), P(u0, top[i], -0.003f), -In((u0 + u1) * 0.5f), back);
            }
        }

        /// <summary>A wall made in Blender: the repeating relief `t` with its own picture, `sc` = how many times life size.</summary>
        public void Tiled(Tile t, float sc)
        {
            float cell = (sample ? 0.0055f : 0.0062f) * Mathf.Max(0.7f, sc), size = t.size * sc, deep = Mathf.Min(maxD, t.depth * sc);
            if (!sample) skin = BlendArt.Tex(t.name);
            reach = 0.8f * deep / maxD;
            nu = Mathf.Clamp(Mathf.RoundToInt(L / cell), 12, 330);
            nv = Mathf.Clamp(Mathf.RoundToInt(H / cell), 8, 170);
            D = new float[nu + 1, nv + 1];
            top = new float[nu + 1];
            var V = new Vector3[nu + 1, nv + 1];
            float off = (seed % 7) * 0.13f * size;
            for (int i = 0; i <= nu; i++)
            {
                top[i] = H - 0.003f;
                for (int j = 0; j <= nv; j++)
                {
                    float u = L * i / nu, y = top[i] * j / nv;
                    D[i, j] = deep * (0.05f + 0.95f * t.At((u + off) / sc, y / sc));
                    V[i, j] = P(u, y, D[i, j]);
                }
            }
            int st = solid.VertCount;
            var white = new Color32(255, 255, 255, 255);
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    var n = Vector3.Cross(V[Mathf.Min(nu, i + 1), j] - V[Mathf.Max(0, i - 1), j], V[i, Mathf.Min(nv, j + 1)] - V[i, Mathf.Max(0, j - 1)]).normalized;
                    float u = L * i / nu + off, y = V[i, j].y - y0;
                    solid.Vert(V[i, j], n, new Vector2(u / size, y / size), sample ? t.Col(u / sc, y / sc) : white);
                }
            for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++)
            {
                int a = st + i * (nv + 1) + j, b = a + nv + 1;
                solid.Quad(a, b, b + 1, a + 1);
            }
            // the cut edges: at both ends, along the top, and the back
            Color32 back = Flora.Shade(t.Col(0.1f, 0.1f), sample ? 0.6f : 1f);
            if (!sample) back = new Color32(150, 150, 150, 255);
            for (int e = 0; e < 2; e++)
            {
                int i = e == 0 ? 0 : nu;
                float u = e == 0 ? 0 : L;
                var n = Along(u) * (e == 0 ? -1f : 1f);
                for (int j = 0; j < nv; j++) Quad(solid, P(u, V[i, j].y - y0, -0.004f), V[i, j], V[i, j + 1], P(u, V[i, j + 1].y - y0, -0.004f), n, back);
            }
            for (int i = 0; i < nu; i++)
            {
                float u0 = L * i / nu, u1 = L * (i + 1) / nu;
                Quad(solid, V[i, nv], V[i + 1, nv], P(u1, top[i + 1], -0.004f), P(u0, top[i], -0.004f), Vector3.up, back);
                Quad(solid, P(u0, 0, -0.004f), P(u1, 0, -0.004f), P(u1, top[i + 1], -0.004f), P(u0, top[i], -0.004f), -In((u0 + u1) * 0.5f), back);
            }
        }

        /// <summary>A Blender model growing on (`lie` = lying flat against) the wall at (u, y). Goes into the leaf mesh: no ink, and with a
        /// full alpha it keeps still.</summary>
        public void Put(string model, float u, float y, float s, float turn, float lie = 1f, float lift = 0f)
        {
            var n = Nrm(u, y);
            var flat = Quaternion.LookRotation(Vector3.Cross(Along(u), n), n) * Quaternion.Euler(0, turn, 0);
            var up = Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(0, turn, 0);
            leaf.Append(BlendArt.Mesh(model), Matrix4x4.TRS(On(u, y, lift), Quaternion.Slerp(up, flat, lie), Vector3.one * s), new Color32(255, 255, 255, 255));
        }

        /// <summary>A one-sided quad facing `n`.</summary>
        public static void Quad(MB mb, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color32 col)
        {
            int x = mb.Vert(a, n, Vector2.zero, col), y = mb.Vert(b, n, Vector2.zero, col), z = mb.Vert(c, n, Vector2.zero, col), w = mb.Vert(d, n, Vector2.zero, col);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), n) >= 0) mb.Quad(x, y, z, w);
            else mb.Quad(x, w, z, y);
        }

        /// <summary>For walls made of single pieces (columns, trunks): what the depth lookup and the collider believe.</summary>
        public void Shape(Func<float, float, float> metres, Func<float, float> topAt, float cell = 0.03f)
        {
            nu = Mathf.Clamp(Mathf.RoundToInt(L / (cell * q)), 12, 160);
            float tm = 0;
            top = new float[nu + 1];
            for (int i = 0; i <= nu; i++) { top[i] = topAt(L * i / nu); tm = Mathf.Max(tm, top[i]); }
            nv = Mathf.Clamp(Mathf.RoundToInt(tm / (cell * q)), 6, 70);
            D = new float[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) D[i, j] = metres(L * i / nu, top[i] * j / nv);
        }

        /// <summary>The collider: the surface at half the resolution.</summary>
        public Mesh Hull()
        {
            var mb = new MB { keepFlush = true };
            var w = new Color32(255, 255, 255, 255);
            int a = Mathf.Clamp(Mathf.RoundToInt(L / (0.05f * q)), 8, 80), b = Mathf.Clamp(Mathf.RoundToInt(H / (0.05f * q)), 5, 40);
            for (int i = 0; i <= a; i++)
            {
                float u = L * i / a, t = Mathf.Max(0.01f, Top(u));
                for (int j = 0; j <= b; j++)
                {
                    float y = t * j / b;
                    mb.Vert(P(u, y, Dep(u, y)), Vector3.up, Vector2.zero, w);
                }
            }
            for (int i = 0; i < a; i++) for (int j = 0; j < b; j++)
            {
                int k = i * (b + 1) + j, l = k + b + 1;
                mb.Quad(k, l, l + 1, k + 1);
            }
            return mb.ToMesh("backhull");
        }
    }

    /// <summary>One stream of water (or sand) running down a backdrop wall.</summary>
    public sealed class BackFall
    {
        public readonly List<Vector3> l = new List<Vector3>(), c = new List<Vector3>(), rr = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<float> v = new List<float>();
        public bool sand;
        public Vector3 foot, inward;
        public float width;

        /// <summary>The sheet itself; u across, v = metres fallen (the texture scrolls down it).</summary>
        public Mesh Sheet(float q)
        {
            var mb = new MB { keepFlush = true };
            var w = new Color32(255, 255, 255, 255);
            for (int i = 0; i < c.Count; i++)
            {
                float t = v[i] / (0.35f * q);
                mb.Vert(l[i], (n[i] + (l[i] - c[i]).normalized * 0.7f).normalized, new Vector2(0, t), w);
                mb.Vert(c[i], n[i], new Vector2(0.5f, t), w);
                mb.Vert(rr[i], (n[i] + (rr[i] - c[i]).normalized * 0.7f).normalized, new Vector2(1, t), w);
            }
            for (int i = 0; i + 1 < c.Count; i++)
            {
                int a = i * 3, b = a + 3;
                foreach (int k in new[] { 0, 1 })
                {
                    mb.Quad(a + k, a + k + 1, b + k + 1, b + k);
                    mb.Quad(a + k, b + k, b + k + 1, a + k + 1);
                }
            }
            return mb.ToMesh("fall");
        }

        /// <summary>For the shop's sample: plain coloured, not moving.</summary>
        public void Solid(MB mb)
        {
            Color32 a = Flora.C(sand ? "f0cf8c" : "bfeaff"), b = Flora.C(sand ? "e0b36a" : "f4fdff");
            for (int i = 0; i + 1 < c.Count; i++)
            {
                var k = (i & 1) == 0 ? a : b;
                BackWall.Quad(mb, l[i], c[i], c[i + 1], l[i + 1], n[i], k);
                BackWall.Quad(mb, c[i], rr[i], rr[i + 1], c[i + 1], n[i], k);
            }
        }
    }

    /// <summary>What moves on a backdrop besides its plants: running water and sand, the foam where they land, glowing cracks.</summary>
    public class BackLive : MonoBehaviour
    {
        TankView tv;
        BackWall w;
        float q;
        readonly List<Material> water = new List<Material>();
        readonly List<Transform> foam = new List<Transform>();
        Material glow;
        float fxT;
        static readonly int _FloorY = Shader.PropertyToID("_FloorY"), _Glow = Shader.PropertyToID("_GlowStrength");

        public static void Attach(BackArt.Built b)
        {
            if (b.w.falls.Count == 0 && b.w.vents.Count == 0) return;
            var live = b.root.AddComponent<BackLive>();
            live.w = b.w;
            live.q = b.w.q;
            foreach (var f in b.w.falls)
            {
                var m = new Material(Mats.Toon(Color.white, f.sand ? BackArt.SandTex : BackArt.WaterTex, false, 0f, 0f, "fall")) { name = "Fall", renderQueue = 2920 };
                m.SetVector("_Scroll", new Vector4(0, f.sand ? 0.55f : 1.05f, 0, 0));
                Mats.MakeObj("Fall", f.Sheet(b.w.q), m, b.root.transform, false).layer = Layers.Prop;
                live.water.Add(m);
                // the splash (or the dust) where it lands
                var mb = new MB { keepFlush = true };
                var r = new System.Random(b.w.seed + live.foam.Count);
                int n = f.sand ? 7 : 12;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2.4f, e = Mathf.Sqrt((i + 0.5f) / n);
                    var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (f.width * (f.sand ? 0.75f : 0.85f) * e);
                    float s = f.width * Flora.R(r, 0.16f, 0.3f) * (1.2f - e * 0.6f);
                    mb.Sphere(o + Vector3.up * (s * 0.2f), new Vector3(s, s * (f.sand ? 0.4f : 0.7f), s), 5, 8, f.sand ? Flora.C("f3d69c") : Flora.C(i % 3 == 0 ? "dff5ff" : "ffffff"));
                }
                var go = Mats.MakeObj("Foam", mb.ToMesh("foam"), Flora.Leafy(0f, 1f), b.root.transform, false);
                go.layer = Layers.Prop;
                go.transform.localPosition = f.foot + f.inward * (f.width * 0.25f);
                live.foam.Add(go.transform);
            }
            if (b.w.vents.Count > 0)
            {
                live.glow = new Material(b.wall.GetComponent<MeshRenderer>().sharedMaterial) { name = "LavaWall" };
                b.wall.GetComponent<MeshRenderer>().sharedMaterial = live.glow;
            }
        }

        void Start() { tv = GetComponentInParent<TankView>(); LateUpdate(); }

        void LateUpdate()
        {
            if (tv == null) return;
            float line = tv.WaterTopLocal, bed = tv.baseY;
            bool wet = line > bed + 0.03f;
            for (int i = 0; i < water.Count; i++)
            {
                var f = w.falls[i];
                var p = foam[i].localPosition;
                float y = f.sand ? f.foot.y : Mathf.Max(line, bed) - 0.002f;
                water[i].SetFloat(_FloorY, y - 0.004f);
                foam[i].localPosition = new Vector3(p.x, y, p.z);
                float s = 1f + 0.1f * Mathf.Sin(Time.time * 7f + i * 2f);
                foam[i].localScale = new Vector3(s, 1f + 0.25f * Mathf.Sin(Time.time * 11f + i), 2f - s);
            }
            if (glow != null) glow.SetFloat(_Glow, 2.1f + 0.7f * Mathf.Sin(Time.time * 1.7f) + 0.25f * Mathf.Sin(Time.time * 5.3f));
            // bubbles where it lands and out of the vents, only for somebody close enough to see them
            fxT -= Time.deltaTime;
            if (fxT > 0) return;
            fxT = 0.12f;
            var cam = PlayerController.Cam;
            if (cam == null || (cam.transform.position - tv.transform.position).sqrMagnitude > 81f * tv.K) return;
            float fs = Fx.Scale;
            Fx.Scale = Mathf.Clamp(q, 0.5f, 2f) * tv.K;
            if (!wet) { Fx.Scale = fs; return; }
            for (int i = 0; i < foam.Count; i++)
            {
                var f = w.falls[i];
                var at = foam[i].position + tv.transform.TransformVector(new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f) * f.width, 0, UnityEngine.Random.Range(-0.3f, 0.3f) * f.width));
                if (f.sand)
                {
                    if (UnityEngine.Random.value < 0.35f) Fx.Dust(at, Vector3.up, new Color(0.95f, 0.83f, 0.6f), 1);
                }
                else
                {
                    Fx.Bubbles(at + Vector3.down * (UnityEngine.Random.Range(0.02f, 0.08f) * q * tv.K), 1);
                    if (UnityEngine.Random.value < 0.25f) Fx.Splash(at, Vector3.up, 1);
                }
            }
            foreach (var v in w.vents) if (UnityEngine.Random.value < 0.4f && y0(v) < line - 0.02f) Fx.Bubbles(tv.transform.TransformPoint(w.P(v.x, v.y, v.z)), 1);
            Fx.Scale = fs;
        }

        float y0(Vector3 v) => w.y0 + v.y;

        void OnDestroy()
        {
            foreach (var m in water) if (m != null) Destroy(m);
            if (glow != null) Destroy(glow);
        }
    }
}

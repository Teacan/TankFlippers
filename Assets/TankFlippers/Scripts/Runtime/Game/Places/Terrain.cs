using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The land round the town (the town's own hillside is in Relief.cs): past the houses rolling foothills climb into
    /// mountains with rock on the steep faces and snow on the peaks, under a forest that thins out up the slopes; the
    /// colours fade into the haze with distance. Above Hillcrest, the town's highest street, a forest hill inside the
    /// town limits is walkable: the Wildwood Trail leaves the street between two houses, crosses a meadow and climbs through the
    /// trees to the Harbour View lookout on top.
    /// Heights are a pure function of the town-space position (<see cref="LandH"/>), so every peer builds the same
    /// ground; what stands on it (<see cref="LandY"/>) is read from the mesh itself (the same triangles as the collider).
    /// Everything is placed root-local, so it works under a job's TownFrame too.</summary>
    public static partial class Locations
    {
        // the walkable forest hill (inside the town limits) and the town with its tree belt
        public const float HillX0 = -150f, HillX1 = 214f, HillZ0 = 174f, HillZ1 = 249f;
        const float FlatX0 = -176f, FlatX1 = 240f;
        static float FlatZ0 => TownJobs ? -1e5f : -96f;
        // the mesh lattice
        const float LandCell = 5f, LandX0 = -470f, LandX1 = 540f, LandZ1 = 702f;
        static float LandZ0 => TownJobs ? CoastZ - 6f : -328f;
        static float CoastLine => CoastZ - RoadNet.Clear;
        public static readonly Vector2 Lookout = new Vector2(5f, 237f);
        static readonly Vector2 ViewFrom = new Vector2(4f, 232f), HazeC = new Vector2(35f, 17f);
        static readonly Vector2[] TrailCtl = {
            new Vector2(5f, UpZ + 5.4f), new Vector2(5f, 156f), new Vector2(5f, 174f), new Vector2(2f, 184f), new Vector2(-2.5f, 194f),
            new Vector2(2f, 204f), new Vector2(11f, 212f), new Vector2(16f, 221f), new Vector2(16f, 229f), new Vector2(12.5f, 235.5f),
            new Vector2(10.6f, 237.4f) };
        static readonly List<Vector2> trail = new List<Vector2>();
        static float lookoutH = float.NaN;
        /// <summary>Where the town's forest belt put trees on the hill, so the hill wood keeps its distance from them.</summary>
        static readonly List<Vector2> beltSpots = new List<Vector2>();

        static float S01(float x, float a, float b)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Pn(float x, float z, float f, float o) => Mathf.Clamp01(Mathf.PerlinNoise(x * f + o + 400f, z * f + o * 0.73f + 411f));

        /// <summary>Called first thing in Town(): the trail's path (trees and buildings keep off it).</summary>
        static void LandPrep()
        {
            lookoutH = float.NaN;
            trail.Clear();
            beltSpots.Clear();
            for (int k = 0; k + 1 < TrailCtl.Length; k++)
            {
                Vector2 p0 = TrailCtl[Mathf.Max(0, k - 1)], p1 = TrailCtl[k], p2 = TrailCtl[k + 1],
                    p3 = TrailCtl[Mathf.Min(TrailCtl.Length - 1, k + 2)];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 0.8f));
                for (int s = 0; s < n; s++)
                {
                    float t = s / (float)n, t2 = t * t, t3 = t2 * t;
                    trail.Add(0.5f
                        * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
                }
            }
            trail.Add(TrailCtl[TrailCtl.Length - 1]);
        }

        /// <summary>Distance from a town-space point to the Wildwood Trail.</summary>
        static float TrailDist(float x, float z)
        {
            if (z < UpZ || z > 244f || x < -18f || x > 32f) return 99f;
            var p = new Vector2(x, z);
            float best = 99f;
            for (int i = 0; i + 1 < trail.Count; i++)
            {
                Vector2 a = trail[i], ab = trail[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// <summary>The meadow below the lookout: kept free of trees so the view over the town stays open (and the
        /// town sees the hill).</summary>
        static bool InView(float x, float z)
        {
            float dz = ViewFrom.y - z;
            if (dz < -2f || dz > 75f || z < HillZ0 - 6f) return false;
            return Mathf.Abs(x - ViewFrom.x) < 7f + Mathf.Max(0f, dz) * 0.72f;
        }

        // ------------------------------------------------------------------ heights
        /// <summary>The forest hill inside the town limits: a slow rise to the north, the lookout knoll, a lower knoll in
        /// the west and a shoulder in the east. Never steeper than about 30°.</summary>
        static float HillRaw(float x, float z)
        {
            if (z <= HillZ0) return 0f;
            float rise = S01(z, HillZ0, HillZ0 + 85f) * (3f + 3f * Pn(x, 0f, 0.02f, 3.3f));
            float bx = (x - Lookout.x) / 46f, bz = (z - Lookout.y) / 30f;
            float bump = 12f * Mathf.Exp(-0.5f * (bx * bx + bz * bz));
            float kx = (x + 60f) / 35f, kz = (z - 224f) / 22f;
            bump += 7f * Mathf.Exp(-0.5f * (kx * kx + kz * kz));
            kx = (x - 150f) / 40f;
            kz = (z - 232f) / 25f;
            bump += 9f * Mathf.Exp(-0.5f * (kx * kx + kz * kz));
            float detail = (Pn(x, z, 0.06f, 21.1f) - 0.5f) * 1.6f;
            return Mathf.Max(0f, rise + bump + detail) * S01(z, HillZ0, HillZ0 + 34f);
        }

        static float LookoutH
        {
            get
            {
                if (float.IsNaN(lookoutH)) lookoutH = HillRaw(Lookout.x, Lookout.y);
                return lookoutH;
            }
        }

        static float HillH(float x, float z)
        {
            float h = HillRaw(x, z);
            float dl = Vector2.Distance(new Vector2(x, z), Lookout);
            if (dl < 24f) h = Mathf.Lerp(h, LookoutH, 1f - S01(dl, 7f, 24f)); // the lookout's level top
            return h;
        }

        /// <summary>How far a point lies outside the flat town and its belt.</summary>
        static float FlatDist(float x, float z)
        {
            float dx = Mathf.Max(Mathf.Max(FlatX0 - x, x - FlatX1), 0f), dz = Mathf.Max(Mathf.Max(FlatZ0 - z, z - HillZ0), 0f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The hills and mountains outside the town, on top of the town's own slope (`ground`).</summary>
        static float Wild(float x, float z, float ground)
        {
            float d = FlatDist(x, z);
            if (d <= 0f) return ground;
            float n1 = Pn(x, z, 0.011f, 31.7f), n2 = Pn(x, z, 0.0045f, 77.1f), n3 = Pn(x, z, 0.0021f, 12.3f);
            float ridge = 1f - Mathf.Abs(2f * n2 - 1f);
            ridge *= ridge;
            float foot = S01(d, 0f, 90f) * (6f + 24f * n1);
            float mount = S01(d, 110f, 330f) * (36f + 100f * ridge * (0.55f + 0.45f * n3));
            float crag = S01(d, 40f, 160f) * ((Pn(x, z, 0.021f, 5.3f) - 0.5f) * 12f + (Pn(x, z, 0.047f, 9.1f) - 0.5f) * 4f);
            float far = Mathf.Max(0f, foot + mount + crag);
            // inside the town limits the forest hill rules; past them the land climbs
            float hill = HillH(x, z);
            float ox = Mathf.Max(Mathf.Max(HillX0 - x, x - HillX1), 0f), oz = Mathf.Max(z - HillZ1, 0f);
            float w = S01(Mathf.Sqrt(ox * ox + oz * oz), 0f, 25f);
            float h = Mathf.Lerp(hill, Mathf.Max(far, hill), w);
            if (TownJobs) h *= S01(z, CoastLine, CoastLine + 70f); // down to the beach
            return ground + h;
        }

        static float GridH(int i, int j) => LandH(LandX0 + i * LandCell, LandZ0 + j * LandCell);

        /// <summary>The height of the land's mesh (and its collider) at a town-space point: the triangles between the
        /// lattice points, split along the same diagonal as the mesh.</summary>
        public static float LandMeshH(float x, float z)
        {
            float fx = (x - LandX0) / LandCell, fz = (z - LandZ0) / LandCell;
            int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
            fx -= i;
            fz -= j;
            float h00 = GridH(i, j), h01 = GridH(i, j + 1), h11 = GridH(i + 1, j + 1), h10 = GridH(i + 1, j);
            return fz >= fx ? h00 + fz * (h01 - h00) + fx * (h11 - h01) : h00 + fx * (h10 - h00) + fz * (h11 - h10);
        }

        /// <summary>Foot of a tree on the land (a little sunk, so no root floats on a slope).</summary>
        static float BeltY(float x, float z) => LandY(x, z) - 0.12f;

        static float LandSlope(float x, float z)
        {
            float gx = LandH(x + 2.5f, z) - LandH(x - 2.5f, z), gz = LandH(x, z + 2.5f) - LandH(x, z - 2.5f);
            return Mathf.Sqrt(gx * gx + gz * gz) / 5f;
        }

        // ------------------------------------------------------------------ colours
        static Color L(string hex) => H(hex).linear;
        static Color avgTex;
        static Material landTex, landFlat;
        // the land's colours (looked up once: the ground is coloured on several threads)
        static readonly Color LGrass = L("6fc05a"), LDry = L("a3b35f"), LWood = L("3f7a34"), LRockA = L("8b877f"), LRockB = L("6f6b66"),
            LSnow = L("eef2f6"), LHaze = L("b9cde0");

        /// <summary>The land's materials: textured grass where it's green, plain colour for rock and snow.</summary>
        static void LandMats()
        {
            Color grassA = H("6fc05a"), grassB = H("58a848");
            var ratio = new Color(grassB.r / grassA.r, grassB.g / grassA.g, grassB.b / grassA.b, 1f);
            avgTex = Color.Lerp(Color.white, ratio, 0.5f).linear;
            landTex = Mats.Toon(Color.white, Tex.Noisy(Color.white, ratio, 6f, 11, "landgrass"), false, 0.1f, 0.02f, "landgrass");
            Mats.Behind(landTex, 28);
            landTex.SetTextureScale(Mats._BaseMap, new Vector2(0.5f, 0.5f));
            landFlat = Mats.Behind(Mats.Toon(Color.white, null, false, 0.1f, 0f, "landflat"), 28);
        }

        /// <summary>How much forest grows here (0..1): the far forest by a slow noise, thinning up the slopes.</summary>
        static float FarForest(float x, float z, float h, float slope)
            => S01(Pn(x, z, 0.008f, 44.4f), 0.38f, 0.62f) * (1f - S01(h, 50f, 72f)) * (1f - S01(slope, 0.55f, 0.85f));

        /// <summary>The hill forest (inside and just past the north limits): denser up the hill, clearings by noise.</summary>
        static float HillForest(float x, float z)
            => S01(Pn(x, z, 0.03f, 61.7f), 0.25f, 0.55f) * (0.35f + 0.65f * S01(z, HillZ0 + 6f, HillZ0 + 35f));

        static bool InHillWood(float x, float z) => x > HillX0 - 23f && x < HillX1 + 23f && z > HillZ0 && z < HillZ0 + 112f;

        /// <summary>The land's colour as it should look (linear), and how much of it is rock or snow. h = its height above
        /// the town's slope.</summary>
        static Color LandColor(float x, float z, float h, float slope, out float rs)
        {
            float nr = Pn(x, z, 0.013f, 81.3f), ns = Pn(x, z, 0.009f, 17.9f), nd = Pn(x, z, 0.006f, 52.2f);
            var grass = LGrass * avgTex;
            grass.a = 1;
            Color c = grass;
            c = Color.Lerp(c, LDry, S01(nd, 0.55f, 0.8f) * (1f - S01(slope, 0.25f, 0.5f)) * S01(h, 4f, 25f) * 0.7f);
            float fw = InHillWood(x, z) ? (InView(x, z) ? 0f : HillForest(x, z)) : FarForest(x, z, h, slope);
            c = Color.Lerp(c, LWood, fw * 0.7f);
            float rock = Mathf.Max(S01(slope, 0.8f, 1.2f), S01(h, 68f + 22f * nr, 92f + 22f * nr));
            c = Color.Lerp(c, Color.Lerp(LRockA, LRockB, nr), rock);
            float snow = S01(h, 106f + 18f * ns, 120f + 18f * ns) * (1f - 0.8f * S01(slope, 1.0f, 1.5f));
            c = Color.Lerp(c, LSnow, snow);
            rs = Mathf.Max(rock, snow);
            c = Color.Lerp(c, LHaze, Haze(x, z));
            c.a = 1;
            return c;
        }

        static float Haze(float x, float z) => S01(Vector2.Distance(new Vector2(x, z), HazeC), 220f, 720f) * 0.6f;

        static uint HashU(int a, int b, int k)
        {
            unchecked
            {
                uint h = (uint)a * 0x8da6b343u ^ (uint)b * 0xd8163841u ^ (uint)k * 0xcb1ab31fu;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return h;
            }
        }

        static float Hash01(int a, int b, int k) => (HashU(a, b, k) & 0xffffff) / 16777216f;

        // ------------------------------------------------------------------ building it
        /// <summary>The land mesh (textured grass where it's green, plain colour for rock and snow), the far forest, the
        /// collider over the walkable hill, the hill forest, the trail and the lookout. Runs inside Forest(), before the
        /// town's chunks are merged.</summary>
        static void Land(Transform root)
        {
            int nx = Mathf.CeilToInt((LandX1 - LandX0) / LandCell), nz = Mathf.CeilToInt((LandZ1 - LandZ0) / LandCell);
            var hg = new float[nx + 3, nz + 3];
            System.Threading.Tasks.Parallel.For(-1, nx + 2, i =>
            {
                for (int j = -1; j <= nz + 1; j++) hg[i + 1, j + 1] = GridH(i, j);
            });
            var col = new Color[nx + 1, nz + 1];
            var rs = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                {
                    float h = hg[i + 1, j + 1];
                    float slope = new Vector2(hg[i + 2, j + 1] - hg[i, j + 1], hg[i + 1, j + 2] - hg[i + 1, j]).magnitude / (2f * LandCell);
                    float cx = LandX0 + i * LandCell, cz = LandZ0 + j * LandCell;
                    col[i, j] = LandColor(cx, cz, h - BaseAt(cx, cz), slope, out rs[i, j]);
                }
            var trees = FarTreeSet();
            Color32 hazeRaw = (Color32)L("b9cde0");
            const int CH = 25;
            int stride = CH + 1;
            var vix = new int[2 * stride * stride];
            int chunks = 0, farTrees = 0;
            for (int ci = 0; ci < nx; ci += CH)
                for (int cj = 0; cj < nz; cj += CH)
                {
                    var mb = new MB();
                    for (int k = 0; k < vix.Length; k++) vix[k] = -1;
                    int Vx(int i, int j, int s)
                    {
                        int key = s * stride * stride + (i - ci) * stride + (j - cj);
                        if (vix[key] >= 0) return vix[key];
                        float x = LandX0 + i * LandCell, z = LandZ0 + j * LandCell;
                        var n = new Vector3(hg[i, j + 1] - hg[i + 2, j + 1], 2f * LandCell, hg[i + 1, j] - hg[i + 1, j + 2]).normalized;
                        Color c = col[i, j];
                        if (s == 0) c = new Color(c.r / avgTex.r, c.g / avgTex.g, c.b / avgTex.b, 1f); // the texture darkens it back
                        return vix[key] = mb.Vert(new Vector3(x, hg[i + 1, j + 1], z), n, new Vector2(x, z), (Color32)c);
                    }
                    for (int i = ci; i < Mathf.Min(ci + CH, nx); i++)
                        for (int j = cj; j < Mathf.Min(cj + CH, nz); j++)
                        {
                            float x0 = LandX0 + i * LandCell, z0 = LandZ0 + j * LandCell;
                            if (InTownRect(x0 + LandCell * 0.5f, z0 + LandCell * 0.5f)) continue; // the town's own ground is there
                            int s = Mathf.Max(Mathf.Max(rs[i, j], rs[i, j + 1]), Mathf.Max(rs[i + 1, j + 1], rs[i + 1, j])) > 0.03f ? 1 : 0;
                            int a = Vx(i, j, s), b = Vx(i, j + 1, s), c = Vx(i + 1, j + 1, s), d = Vx(i + 1, j, s);
                            mb.Sub(s);
                            mb.Quad(a, b, c, d);
                        }
                    // the far forest on this chunk: one candidate per 8 m cell, kept by the forest's density
                    mb.Sub(1);
                    float cx0 = LandX0 + ci * LandCell, cz0 = LandZ0 + cj * LandCell;
                    for (float gx = Mathf.Ceil(cx0 / 8f) * 8f; gx < cx0 + CH * LandCell && gx < LandX1; gx += 8f)
                        for (float gz = Mathf.Ceil(cz0 / 8f) * 8f; gz < cz0 + CH * LandCell && gz < LandZ1; gz += 8f)
                        {
                            int ix = Mathf.RoundToInt(gx / 8f), iz = Mathf.RoundToInt(gz / 8f);
                            float x = gx + (Hash01(ix, iz, 1) - 0.5f) * 7f, z = gz + (Hash01(ix, iz, 2) - 0.5f) * 7f;
                            if (FlatDist(x, z) <= 1f || InHillWood(x, z)) continue;
                            if (TownJobs && z < CoastLine + 18f) continue;
                            float h = LandH(x, z) - BaseAt(x, z), slope = LandSlope(x, z);
                            if (Hash01(ix, iz, 3) > FarForest(x, z, h, slope)) continue;
                            float sc = (0.8f + 0.7f * Hash01(ix, iz, 4)) * (1f - 0.35f * S01(h, 30f, 70f));
                            int v = (int)(Hash01(ix, iz, 5) * 8f) & 7;
                            if (h > 35f && v >= 4) v -= 4; // pines up the slopes
                            mb.Add(trees[v], new Vector3(x, LandY(x, z) - 0.3f, z), Hash01(ix, iz, 6) * 360f, sc, hazeRaw, Haze(x, z));
                            farTrees++;
                        }
                    if (mb.VertCount == 0) continue;
                    var mesh = mb.ToMesh("land" + ci + "_" + cj);
                    var mats = mesh.subMeshCount > 1 ? new[] { landTex, landFlat } : new[] { landTex };
                    Mats.MakeObj("Land" + ci + "_" + cj, mesh, mats, root);
                    chunks++;
                }
            LandCollider(root, hg);
            HillWood(root);
            Trail(root);
            LookoutDeck(root);
            if (TownJobs) foreach (var x in new[] { -445f, 515f }) // the beach past both ends of the promenade
                {
                    var sand = new MB();
                    sand.Box(new Vector3(x, HCoast - 0.05f, CoastLine - 7f), new Vector3(60f, 0.1f, 14f), C("e6d6a8"));
                    EnvArt.Obj("BeachEnd", sand, root, Vector3.zero, 0, false);
                }
            Debug.Log("[TF] land: " + chunks + " chunks, " + farTrees + " far trees, " + hillTrees + " hill trees");
        }

        /// <summary>The collider under the walkable hill north of the town's own ground (the rest of the land is out of reach
        /// behind the town limits).</summary>
        static void LandCollider(Transform root, float[,] hg)
        {
            int i0 = Mathf.FloorToInt((HillX0 - 15f - LandX0) / LandCell), i1 = Mathf.CeilToInt((HillX1 + 15f - LandX0) / LandCell);
            int j0 = Mathf.RoundToInt((TownZ1 - LandZ0) / LandCell), j1 = Mathf.CeilToInt((HillZ1 + 15f - LandZ0) / LandCell);
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int w = j1 - j0 + 1;
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                    verts.Add(new Vector3(LandX0 + i * LandCell, hg[i + 1, j + 1], LandZ0 + j * LandCell));
            for (int i = 0; i < i1 - i0; i++)
                for (int j = 0; j < j1 - j0; j++)
                {
                    int a = i * w + j, b = a + 1, c = a + w + 1, d = a + w;
                    tris.Add(a);
                    tris.Add(b);
                    tris.Add(c);
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(d);
                }
            var mesh = new Mesh { name = "landcol" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("LandCollider");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<GroundMark>();
        }

        /// <summary>Low trees for the far forest: four pines and four broadleaves (a few dozen vertices each).</summary>
        static MB[] FarTreeSet()
        {
            var set = new MB[8];
            Color32 trunk = C("6a4a32");
            Color32[] pines = { C("2f6a3c"), C("3a7442"), C("2c5f40"), C("44804a") };
            Color32[] rounds = { C("4a8a3a"), C("5a9a40"), C("3f7f3a"), C("6aa048") };
            for (int k = 0; k < 4; k++)
            {
                var p = new MB();
                p.Cylinder(Vector3.zero, 2.4f, 0.24f, 0.18f, 5, trunk, false);
                p.Cone(new Vector3(0, 1.6f, 0), 5.2f, 2.3f + 0.2f * k, 7, pines[k]);
                p.Cone(new Vector3(0, 4.2f, 0), 4.6f, 1.6f + 0.15f * k, 7, Mats.Shade(pines[k], 1.1f));
                set[k] = p;
                var r = new MB();
                r.Cylinder(Vector3.zero, 3.0f, 0.28f, 0.2f, 5, trunk, false);
                r.Sphere(new Vector3(0, 4.6f, 0), new Vector3(2.6f, 2.5f, 2.6f), 4, 6, rounds[k]);
                r.Sphere(new Vector3(0.9f, 5.6f, 0.4f), new Vector3(1.6f, 1.5f, 1.6f), 3, 5, Mats.Shade(rounds[k], 1.08f));
                set[4 + k] = r;
            }
            return set;
        }

        // ------------------------------------------------------------------ the forest hill
        static int hillTrees;

        /// <summary>The wood on the hill: full trees with trunks you bump into (inside the limits), boulders, fallen logs
        /// and stumps, ferns and mushrooms (pack), wildflowers in the meadow. Positions come from their own Random and
        /// never depend on the packs; the pack only changes the look (from a second Random).</summary>
        static void HillWood(Transform root)
        {
            hillTrees = 0;
            var pr = new System.Random(4321);
            var spots = new HashSet<long>();
            long Key(float x, float z) => ((long)Mathf.FloorToInt(x / 2.6f) << 32) ^ (uint)Mathf.FloorToInt(z / 2.6f);
            bool Crowded(float x, float z)
            {
                for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
                    if (spots.Contains(Key(x + a * 2.6f, z + b * 2.6f))) return true;
                return false;
            }
            foreach (var b in beltSpots) spots.Add(Key(b.x, b.y));
            bool Inside(float x, float z, float m) => x > HillX0 + m && x < HillX1 - m && z < HillZ1 - m;
            var under = new List<Vector3>();
            for (int i = 0; i < 9000 && hillTrees < 600; i++)
            {
                float x = HillX0 - 23f + (float)pr.NextDouble() * (HillX1 - HillX0 + 46f), z = HillZ0 + 6f + (float)pr.NextDouble() * 106f;
                int mseed = pr.Next();
                float yaw = (float)pr.NextDouble() * 360f, keep = (float)pr.NextDouble();
                if (keep > HillForest(x, z)) continue;
                if (InView(x, z) || TrailDist(x, z) < 3f || Vector2.Distance(new Vector2(x, z), Lookout) < 14f || Crowded(x, z)) continue;
                var p = new Vector3(x, BeltY(x, z), z);
                Put(BeltTree(new System.Random(mseed)), p, yaw);
                if (Inside(x, z, 0.5f)) Solid(p + Vector3.up * 1.1f, new Vector3(0.4f, 2.2f, 0.4f));
                spots.Add(Key(x, z));
                under.Add(p);
                hillTrees++;
            }
            // boulders, fallen logs and stumps
            var rockMb = new MB();
            for (int i = 0, n = 0; i < 400 && n < 34; i++)
            {
                float x = HillX0 + 7f + (float)pr.NextDouble() * 350f, z = HillZ0 + 8f + (float)pr.NextDouble() * 64f,
                    s = 0.5f + (float)pr.NextDouble() * 0.9f;
                float yaw = (float)pr.NextDouble() * 360f;
                int seed = pr.Next();
                if (TrailDist(x, z) < 3f + s || Vector2.Distance(new Vector2(x, z), Lookout) < 12f || Crowded(x, z)) continue;
                var p = new Vector3(x, LandY(x, z) + s * 0.2f, z);
                rockMb.Push(p, Quaternion.Euler(0, yaw, 0));
                Boulder(rockMb, s, new System.Random(seed));
                rockMb.Pop();
                Solid(p + Vector3.up * s * 0.15f, new Vector3(s * 2.2f, s * 1.3f, s * 1.7f), yaw);
                spots.Add(Key(x, z));
                n++;
            }
            for (int i = 0, n = 0; i < 300 && n < 18; i++)
            {
                float x = HillX0 + 7f + (float)pr.NextDouble() * 350f, z = HillZ0 + 10f + (float)pr.NextDouble() * 60f,
                    len = 2.6f + (float)pr.NextDouble() * 2.4f, r = 0.22f + (float)pr.NextDouble() * 0.14f;
                float yaw = (float)pr.NextDouble() * 360f;
                var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                if (InView(x, z) || TrailDist(x, z) < 3.5f + len * 0.5f || Vector2.Distance(new Vector2(x, z), Lookout) < 14f
                    || Crowded(x, z))
                    continue;
                float y = Mathf.Min(LandY(x + dir.x * len * 0.5f, z + dir.z * len * 0.5f),
                    LandY(x - dir.x * len * 0.5f, z - dir.z * len * 0.5f)) + r * 0.7f;
                var p = new Vector3(x, y, z);
                rockMb.Push(p, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0));
                rockMb.Cylinder(new Vector3(0, -len * 0.5f, 0), len, r, r * 0.9f, 7, C("7a5a3e"));
                rockMb.Cylinder(new Vector3(0, len * 0.5f - 0.02f, 0), 0.03f, r * 0.86f, r * 0.86f, 7, C("c8a878"));
                rockMb.Cylinder(new Vector3(0, -len * 0.5f - 0.01f, 0), 0.03f, r * 0.96f, r * 0.96f, 7, C("c8a878"));
                rockMb.Pop();
                Solid(p, new Vector3(r * 2f, r * 2f, len), yaw);
                n++;
            }
            for (int i = 0, n = 0; i < 200 && n < 26; i++)
            {
                float x = HillX0 + 7f + (float)pr.NextDouble() * 350f, z = HillZ0 + 8f + (float)pr.NextDouble() * 64f,
                    r = 0.25f + (float)pr.NextDouble() * 0.15f;
                if (TrailDist(x, z) < 2.5f || Crowded(x, z)) continue;
                var p = new Vector3(x, LandY(x, z) - 0.1f, z);
                rockMb.Cylinder(p, 0.55f, r * 1.25f, r, 8, C("7a5a3e"));
                rockMb.Cylinder(p + Vector3.up * 0.55f, 0.02f, r * 0.94f, r * 0.94f, 8, C("c8a878"));
                Solid(p + Vector3.up * 0.3f, new Vector3(r * 2f, 0.6f, r * 2f));
                spots.Add(Key(x, z));
                n++;
            }
            EnvArt.Obj("HillRocks", rockMb, root, Vector3.zero, 0, false);
            // ferns under the trees and wildflowers in the meadow
            var fr = new System.Random(pr.Next());
            if (NatureArt.HasPlants)
            {
                var r = new System.Random(fr.Next());
                foreach (var t in under)
                {
                    if (r.NextDouble() < 0.4) continue;
                    for (int k = 0, n = 1 + r.Next(3); k < n; k++)
                    {
                        float a = (float)r.NextDouble() * Mathf.PI * 2f, d = 0.6f + (float)r.NextDouble() * 1.6f;
                        float x = t.x + Mathf.Cos(a) * d, z = t.z + Mathf.Sin(a) * d;
                        if (TrailDist(x, z) < 1.4f) continue;
                        var p = new Vector3(x, LandY(x, z) - 0.03f, z);
                        double q = r.NextDouble();
                        if (q < 0.35) NatureArt.Mushroom(Chunk(p), r, p);
                        else if (q < 0.55) NatureArt.Bush(Chunk(p), r, p, 0.9f);
                        else NatureArt.GrassClump(Chunk(p), r, p, true);
                    }
                }
                for (int i = 0; i < 1800; i++)
                {
                    float x = ViewFrom.x - 50f + (float)r.NextDouble() * 100f, z = HillZ0 + 2f + (float)r.NextDouble() * 54f;
                    if (!InView(x, z) || TrailDist(x, z) < 1.4f) continue;
                    var p = new Vector3(x, LandY(x, z) - 0.02f, z);
                    if (r.NextDouble() < 0.3) NatureArt.Flower(Chunk(p), r, p);
                    else NatureArt.GrassClump(Chunk(p), r, p, r.NextDouble() < 0.2);
                }
            }
            else
            {
                // without the pack: little ferns under the trees, dots of flowers in the meadow
                var fern = new MB();
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 72f;
                    fern.Push(Vector3.zero, Quaternion.Euler(-35f, a, 0));
                    fern.Sphere(new Vector3(0, 0.05f, 0.32f), new Vector3(0.12f, 0.03f, 0.36f), 3, 5, C("4a8a3a"));
                    fern.Pop();
                }
                foreach (var t in under)
                {
                    if (fr.NextDouble() < 0.55) continue;
                    float a = (float)fr.NextDouble() * Mathf.PI * 2f, d = 0.7f + (float)fr.NextDouble() * 1.4f;
                    float x = t.x + Mathf.Cos(a) * d, z = t.z + Mathf.Sin(a) * d;
                    if (TrailDist(x, z) < 1.4f) continue;
                    var p = new Vector3(x, LandY(x, z), z);
                    Put(fern, p, (float)fr.NextDouble() * 360f);
                }
                Color32[] petals = { C("fff4f0"), C("ffd040"), C("e85a8a"), C("9a7ae0"), C("ff8a3a") };
                for (int i = 0; i < 900; i++)
                {
                    float x = ViewFrom.x - 50f + (float)fr.NextDouble() * 100f, z = HillZ0 + 2f + (float)fr.NextDouble() * 54f;
                    Color32 pc = petals[fr.Next(petals.Length)];
                    if (!InView(x, z) || TrailDist(x, z) < 1.4f) continue;
                    var p = new Vector3(x, LandY(x, z), z);
                    var fl = Chunk(p);
                    fl.Box(p + new Vector3(0, 0.12f, 0), new Vector3(0.02f, 0.24f, 0.02f), C("4a8a3a"));
                    fl.Box(p + new Vector3(0, 0.25f, 0), new Vector3(0.09f, 0.04f, 0.09f), pc);
                }
            }
        }

        /// <summary>A lumpy grey boulder of size s at the builder's origin (sitting on its base).</summary>
        static void Boulder(MB mb, float s, System.Random r)
        {
            var b = new MB();
            Color32 c = Mats.Shade(C("8a8680"), 0.85f + (float)r.NextDouble() * 0.25f);
            b.Sphere(Vector3.zero, new Vector3(s * 1.1f, s * 0.7f, s * 0.9f), 5, 7, c);
            float o = (float)r.NextDouble() * 50f;
            for (int i = 0; i < b.V.Count; i++)
            {
                var v = b.V[i];
                float k = 0.78f + 0.44f * Mathf.PerlinNoise(v.x * 1.7f + o, v.z * 1.7f + v.y * 1.3f + o);
                b.V[i] = new Vector3(v.x * k, Mathf.Max(v.y * k, -s * 0.25f), v.z * k);
            }
            b.Sphere(new Vector3(s * 0.35f, s * 0.42f, s * 0.1f), new Vector3(s * 0.5f, s * 0.12f, s * 0.42f), 3, 5, C("6aa048")); // moss
            mb.Add(b, Vector3.zero, 0);
        }

        // ------------------------------------------------------------------ the Wildwood Trail
        static void Trail(Transform root)
        {
            var mb = new MB();
            Color32 dirt = C("b49470"), edge = C("9a7a55");
            // the path: three rows of vertices draped on the land
            int prevL = -1, prevC = -1, prevR = -1;
            for (int i = 0; i < trail.Count; i++)
            {
                var a = trail[Mathf.Max(0, i - 1)];
                var b = trail[Mathf.Min(trail.Count - 1, i + 1)];
                var t = (b - a).normalized;
                var side = new Vector2(t.y, -t.x);
                float w = trail[i].y < HillZ0 ? 1.0f : 0.85f;
                Vector2 pl = trail[i] - side * w, pr = trail[i] + side * w, pc = trail[i];
                int vl = mb.Vert(new Vector3(pl.x, LandY(pl.x, pl.y) + 0.06f, pl.y), Vector3.up, Vector2.zero, edge);
                int vc = mb.Vert(new Vector3(pc.x, LandY(pc.x, pc.y) + 0.07f, pc.y), Vector3.up, Vector2.zero, dirt);
                int vr = mb.Vert(new Vector3(pr.x, LandY(pr.x, pr.y) + 0.06f, pr.y), Vector3.up, Vector2.zero, edge);
                if (prevL >= 0)
                {
                    // the side vector points to the right of the walking direction: wind so the strip faces up
                    mb.Quad(prevL, vl, vc, prevC);
                    mb.Quad(prevC, vc, vr, prevR);
                }
                prevL = vl;
                prevC = vc;
                prevR = vr;
            }
            // a split-rail fence along the gap between the houses
            Color32 wood = C("8a6a48");
            foreach (var fx in new[] { 1.4f, 8.6f })
            {
                for (float z = UpZ + 7f; z <= HillZ0 + 0.1f; z += 3f)
                {
                    var a = G3(fx, z);
                    var b = G3(fx, z + 3f);
                    mb.Box(a + Vector3.up * 0.45f, new Vector3(0.12f, 1.1f, 0.12f), wood);
                    if (z + 3f > HillZ0 + 0.1f) continue;
                    mb.Push((a + b) * 0.5f, Quaternion.LookRotation(b - a));
                    foreach (var y in new[] { 0.45f, 0.85f })
                        mb.Box(new Vector3(0, y, 0), new Vector3(0.06f, 0.08f, (b - a).magnitude), Mats.Shade(wood, 1.1f));
                    mb.Pop();
                }
            }
            // trail markers up the hill: a post with a yellow band every 18 m
            float run = 0f;
            for (int i = 1; i < trail.Count; i++)
            {
                run += Vector2.Distance(trail[i], trail[i - 1]);
                if (trail[i].y < HillZ0 + 4f || run < 18f) continue;
                run = 0f;
                var t = (trail[Mathf.Min(trail.Count - 1, i + 1)] - trail[i - 1]).normalized;
                var p2 = trail[i] + new Vector2(t.y, -t.x) * 1.5f;
                var p = new Vector3(p2.x, LandY(p2.x, p2.y), p2.y);
                mb.Box(p + Vector3.up * 0.45f, new Vector3(0.1f, 0.9f, 0.1f), wood);
                mb.Box(p + Vector3.up * 0.78f, new Vector3(0.11f, 0.12f, 0.11f), C("ffd040"));
            }
            // the trailhead: a sign on two posts by the pavement
            var sp = G3(10.3f, UpZ + 6.8f);
            foreach (var dx in new[] { -1.15f, 1.15f }) mb.Box(sp + new Vector3(dx, 1.1f, 0.04f), new Vector3(0.12f, 2.2f, 0.12f), wood);
            EnvArt.Obj("Trail", mb, root, Vector3.zero, 0, false);
            Solid(sp + new Vector3(0, 1.1f, 0.04f), new Vector3(2.5f, 2.2f, 0.15f));
            SignBoard(root, "WILDWOOD TRAIL", sp + new Vector3(0, 1.85f, -0.04f), 180, new Vector2(2.4f, 0.55f), C("3a6a3a"), C("f4e8c8"),
                H("fff8e0"), 0.3f);
            SignBoard(root, "Harbour View lookout · 400 m", sp + new Vector3(0, 1.27f, -0.04f), 180, new Vector2(2.4f, 0.32f), C("f4e8c8"),
                C("3a6a3a"), H("2a4a2a"), 0.17f);
        }

        // ------------------------------------------------------------------ the lookout
        static void LookoutDeck(Transform root)
        {
            const float cx = 4f, cz = 234f, w = 9f, dpt = 4.5f;
            float top = -1f;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) top = Mathf.Max(top, LandY(cx + a * w * 0.5f, cz + b * dpt * 0.5f));
            top += 0.12f;
            var mb = new MB();
            Color32 wood = C("a07a52"), dark = C("7a5a3e"), rail = C("8a6a48");
            for (int k = 0; k < 15; k++)
                mb.Box(new Vector3(cx, top - 0.3f, cz - dpt * 0.5f + 0.15f + k * 0.3f), new Vector3(w, 0.6f, 0.28f), k % 2 == 0 ? wood
                    : Mats.Shade(wood, 0.92f));
            mb.Box(new Vector3(cx, top - 0.31f, cz), new Vector3(w + 0.1f, 0.6f, dpt + 0.1f), dark);
            Solid(new Vector3(cx, top - 0.3f, cz), new Vector3(w, 0.6f, dpt));
            // the rail on the town side, with short returns
            float rz = cz - dpt * 0.5f + 0.08f;
            for (float x = cx - w * 0.5f + 0.1f; x <= cx + w * 0.5f; x += 1.12f)
                mb.Box(new Vector3(x, top + 0.55f, rz), new Vector3(0.1f, 1.1f, 0.1f), rail);
            mb.Box(new Vector3(cx, top + 1.08f, rz), new Vector3(w, 0.08f, 0.14f), Mats.Shade(rail, 1.12f));
            mb.Box(new Vector3(cx, top + 0.6f, rz), new Vector3(w, 0.06f, 0.06f), rail);
            foreach (var sx in new[] { -1f, 1f })
            {
                float x = cx + sx * (w * 0.5f - 0.08f);
                mb.Box(new Vector3(x, top + 0.55f, rz + 0.9f), new Vector3(0.1f, 1.1f, 0.1f), rail);
                mb.Box(new Vector3(x, top + 1.08f, rz + 0.9f), new Vector3(0.14f, 0.08f, 1.8f), Mats.Shade(rail, 1.12f));
                Wall(root, new Vector3(x, top + 0.55f, rz + 0.9f), new Vector3(0.14f, 1.1f, 1.8f));
            }
            Wall(root, new Vector3(cx, top + 0.55f, rz), new Vector3(w, 1.1f, 0.14f));
            // a coin binocular viewer looking over the town
            var bp = new Vector3(cx, top, rz + 0.55f);
            Color32 teal = C("2f8fb0"), steel = C("3a3e46");
            mb.Cylinder(bp, 1.0f, 0.07f, 0.06f, 8, steel);
            mb.RoundBox(bp + new Vector3(0, 1.18f, 0), new Vector3(0.42f, 0.24f, 0.3f), 0.06f, teal, 2);
            foreach (var ex in new[] { -0.09f, 0.09f })
            {
                mb.Push(bp + new Vector3(ex, 1.2f, -0.12f), Quaternion.Euler(-90, 0, 0));
                mb.Cylinder(Vector3.zero, 0.16f, 0.06f, 0.07f, 10, teal);
                mb.Cylinder(new Vector3(0, 0.16f, 0), 0.01f, 0.055f, 0.055f, 10, C("bfe6f0"));
                mb.Pop();
                mb.Push(bp + new Vector3(ex, 1.2f, 0.15f), Quaternion.Euler(90, 0, 0));
                mb.Cylinder(Vector3.zero, 0.06f, 0.035f, 0.035f, 8, steel);
                mb.Pop();
            }
            mb.Box(bp + new Vector3(0.24f, 1.1f, 0.02f), new Vector3(0.06f, 0.12f, 0.08f), C("ffd040"));
            Solid(bp + new Vector3(0, 0.6f, 0), new Vector3(0.45f, 1.2f, 0.35f));
            // benches facing the view
            foreach (var bx in new[] { cx - 2.8f, cx + 2.8f })
            {
                var p = new Vector3(bx, top, cz + 1.2f);
                mb.Add(HouseArt.Bench(C("b08050")), p, 180);
                Solid(p + Vector3.up * 0.4f, new Vector3(1.7f, 0.8f, 0.6f), 180);
            }
            // the sign where the trail comes up
            var sp = new Vector3(cx + w * 0.5f + 2.9f, LandY(cx + w * 0.5f + 2.9f, cz - 0.6f), cz - 0.6f);
            mb.Box(sp + new Vector3(0, 1.0f, 0), new Vector3(0.12f, 2.0f, 0.12f), rail);
            EnvArt.Obj("Lookout", mb, root, Vector3.zero, 0, false);
            SignBoard(root, "HARBOUR VIEW", sp + new Vector3(0.1f, 1.75f, 0), 90, new Vector2(1.9f, 0.45f), C("3a6a3a"), C("f4e8c8"),
                H("fff8e0"), 0.28f);
            SignBoard(root, "lookout · " + Mathf.RoundToInt(LandY(Lookout.x, Lookout.y) - HCoast) + " m above the sea",
                sp + new Vector3(0.1f, 1.28f, 0), 90, new Vector2(1.9f, 0.26f), C("f4e8c8"), C("3a6a3a"), H("2a4a2a"), 0.14f);
        }
    }
}

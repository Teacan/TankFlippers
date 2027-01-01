using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The land round the town (heights: Relief.cs): meadows, fields and groves between the core and its suburbs, and past the
    /// settled land foothills that climb into mountains with rock on the steep faces and snow on the peaks, under a forest that thins
    /// out up the slopes; the colours fade into the haze with distance. North of Hillcrest the Wildwood Trail leaves the street between
    /// two lots and climbs through the trees to the Harbour View lookout on its knoll.
    /// Heights are a pure function of the town-space position (<see cref="LandH"/>), so every peer builds the same
    /// ground; what stands on it (<see cref="LandY"/>) is read from the mesh itself (the same triangles as the collider).
    /// Everything is placed root-local, so it works under a job's TownFrame too.</summary>
    public static partial class Locations
    {
        // the mesh lattice (the squares of Relief.cs lie on it)
        const float LandCell = 5f, LandX0 = -760f, LandX1 = 800f, LandZ0 = -440f, LandZ1 = 760f;
        public static readonly Vector2 Lookout = new Vector2(8f, 388f);
        static readonly Vector2 ViewFrom = new Vector2(7f, 383f), HazeC = new Vector2(20f, -20f);
        static readonly Vector2[] TrailCtl = {
            new Vector2(8f, 297.4f), new Vector2(8f, 307f), new Vector2(8f, 321f), new Vector2(5f, 335f), new Vector2(0.5f, 345f),
            new Vector2(5f, 355f), new Vector2(14f, 363f), new Vector2(19f, 372f), new Vector2(19f, 380f), new Vector2(15.5f, 386.5f),
            new Vector2(13.6f, 388.4f) };
        static readonly List<Vector2> trail = new List<Vector2>();
        /// <summary>Where trees stand already in the open country, so the next one keeps its distance.</summary>
        static readonly HashSet<long> woodSpots = new HashSet<long>();

        static float S01(float x, float a, float b)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Pn(float x, float z, float f, float o) => Mathf.Clamp01(Mathf.PerlinNoise(x * f + o + 400f, z * f + o * 0.73f + 411f));

        /// <summary>The trail's path (trees and buildings keep off it).</summary>
        static void LandPrep()
        {
            woodSpots.Clear();
            if (trail.Count > 0) return;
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
            if (z < 285f || z > 400f || x < -18f || x > 40f) return 99f;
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
            if (dz < -2f || dz > 75f) return false;
            return Mathf.Abs(x - ViewFrom.x) < 7f + Mathf.Max(0f, dz) * 0.72f;
        }

        // ------------------------------------------------------------------ heights
        /// <summary>The knoll of the lookout, level on top (a fifth is its steepest).</summary>
        static float HillH(float x, float z)
        {
            if (z < 310f) return 0f;
            float bx = (x - Lookout.x) / 32f, bz = (z - Lookout.y) / 24f, dl = Vector2.Distance(new Vector2(x, z), Lookout);
            float h = 8.5f * Mathf.Exp(-0.5f * (bx * bx + bz * bz)) + (Pn(x, z, 0.06f, 21.1f) - 0.5f) * 1.2f * S01(z, 330f, 350f);
            return Mathf.Lerp(h, 8.3f, 1f - S01(dl, 7f, 22f));
        }

        /// <summary>The knoll, and the hills and mountains round the settled land, on top of the land itself (`ground`).</summary>
        static float Wild(float x, float z, float ground)
        {
            float h = HillH(x, z), d = hullD.At(x, z);
            if (d <= 0f) return ground + h;
            float n1 = Pn(x, z, 0.011f, 31.7f), n2 = Pn(x, z, 0.0045f, 77.1f), n3 = Pn(x, z, 0.0021f, 12.3f);
            float ridge = 1f - Mathf.Abs(2f * n2 - 1f);
            ridge *= ridge;
            float foot = S01(d, 0f, 90f) * (6f + 24f * n1);
            float mount = S01(d, 110f, 330f) * (36f + 100f * ridge * (0.55f + 0.45f * n3));
            float crag = S01(d, 40f, 160f) * ((Pn(x, z, 0.021f, 5.3f) - 0.5f) * 12f + (Pn(x, z, 0.047f, 9.1f) - 0.5f) * 4f);
            float far = Mathf.Max(0f, foot + mount + crag) * S01(ShoreDist(x, z), 0f, 95f); // down to the beach
            return ground + Mathf.Max(h, far);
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
        static Material landTex, landFlat, landMown;
        // the land's colours (looked up once: the ground is coloured on several threads)
        static readonly Color LGrass = L("6fc05a"), LDry = L("a3b35f"), LWood = L("3f7a34"), LRockA = L("8b877f"), LRockB = L("6f6b66"),
            LSnow = L("eef2f6"), LHaze = L("b9cde0"), LSand = L("ecd9a6"), LWet = L("c9b98a"), LDeep = L("4f9aa8");

        /// <summary>The land's materials: textured grass where it's green, plain colour for rock and snow.</summary>
        static void LandMats()
        {
            Color grassA = H("6fc05a"), grassB = H("58a848");
            var ratio = new Color(grassB.r / grassA.r, grassB.g / grassA.g, grassB.b / grassA.b, 1f);
            avgTex = Color.Lerp(Color.white, ratio, 0.5f).linear;
            landTex = Mats.Toon(Color.white, Tex.Noisy(Color.white, ratio, 6f, 11, "landgrass"), false, 0.1f, 0.02f, "landgrass");
            Mats.Behind(landTex, 28);
            landTex.SetTextureScale(Mats._BaseMap, new Vector2(0.5f, 0.5f));
            // (the same green: only what grows on it is different)
            landMown = Mats.Toon(Color.white, Tex.Noisy(Color.white, ratio, 6f, 11, "landgrass"), false, 0.1f, 0.02f, "landmown");
            Mats.Behind(landMown, 28);
            landMown.SetTextureScale(Mats._BaseMap, new Vector2(0.5f, 0.5f));
            landFlat = Mats.Behind(Mats.Toon(Color.white, null, false, 0.1f, 0f, "landflat"), 28);
        }

        /// <summary>How much forest grows here (0..1): the far forest by a slow noise, thinning up the slopes.</summary>
        static float FarForest(float x, float z, float h, float slope)
            => S01(Pn(x, z, 0.008f, 44.4f), 0.38f, 0.62f) * (1f - S01(h, 50f, 72f)) * (1f - S01(slope, 0.55f, 0.85f));

        /// <summary>How much of a grove stands here in the open country (0..1): patches of wood between the meadows.</summary>
        static float Grove(float x, float z) => S01(Pn(x, z, 0.017f, 61.7f), 0.5f, 0.68f);

        /// <summary>The land's colour as it should look (linear), and how much of it is rock or snow. h = its height above
        /// the town's slope.</summary>
        static Color LandColor(float x, float z, float h, float slope, out float rs)
        {
            float nr = Pn(x, z, 0.013f, 81.3f), ns = Pn(x, z, 0.009f, 17.9f), nd = Pn(x, z, 0.006f, 52.2f);
            var grass = LGrass * avgTex;
            grass.a = 1;
            Color c = grass;
            c = Color.Lerp(c, LDry, S01(nd, 0.55f, 0.8f) * (1f - S01(slope, 0.25f, 0.5f)) * S01(h, 4f, 25f) * 0.7f);
            float d = Mathf.Max(0f, hullD.At(x, z)), wild = S01(d, 0f, 18f);
            float fw = FarForest(x, z, h, slope);
            c = Color.Lerp(c, LWood, fw * wild * 0.7f);
            // (banks are green, too: only what is as steep as a wall is bare)
            float rock = Mathf.Max(S01(slope, Mathf.Lerp(1.15f, 0.8f, wild), Mathf.Lerp(1.6f, 1.2f, wild)),
                S01(h, 68f + 22f * nr, 92f + 22f * nr));
            c = Color.Lerp(c, Color.Lerp(LRockA, LRockB, nr), rock);
            float snow = S01(h, 106f + 18f * ns, 120f + 18f * ns) * (1f - 0.8f * S01(slope, 1.0f, 1.5f));
            c = Color.Lerp(c, LSnow, snow);
            rs = Mathf.Max(rock, snow);
            // the beach, dark where the waves reach it, and the bottom of the sea
            float shore = ShoreDist(x, z);
            if (shore < 14f)
            {
                float sand = 1f - S01(shore + (Pn(x, z, 0.12f, 6.1f) - 0.5f) * 4f, 7f, 10f);
                var beach = Color.Lerp(Color.Lerp(LDeep, LWet, S01(shore, -16f, -1f)), LSand, S01(shore, 0.5f, 3f));
                c = Color.Lerp(c, beach, sand);
                rs = Mathf.Max(rs * (1f - sand), sand);
            }
            c = Color.Lerp(c, LHaze, Haze(x, z) * S01(d, 0f, 90f));
            c.a = 1;
            return c;
        }

        static float Haze(float x, float z) => S01(Vector2.Distance(new Vector2(x, z), HazeC), 420f, 960f) * 0.6f;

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
        /// <summary>The coarse land mesh (textured grass where it's green, plain colour for rock and snow) with its collider wherever
        /// people get to, the far forest, the trail and the lookout. Runs inside Forest(), before the town's chunks are merged.</summary>
        static System.Collections.IEnumerator Land(Transform root)
        {
            int nx = Mathf.CeilToInt((LandX1 - LandX0) / LandCell), nz = Mathf.CeilToInt((LandZ1 - LandZ0) / LandCell);
            var hg = new float[nx + 3, nz + 3];
            System.Threading.Tasks.Parallel.For(-1, nx + 2, i =>
            {
                for (int j = -1; j <= nz + 1; j++) hg[i + 1, j + 1] = GridH(i, j);
            });
            var col = new Color[nx + 1, nz + 1];
            var rs = new float[nx + 1, nz + 1];
            yield return null;
            System.Threading.Tasks.Parallel.For(0, nx + 1, i =>
            {
                for (int j = 0; j <= nz; j++)
                {
                    float h = hg[i + 1, j + 1];
                    float slope = new Vector2(hg[i + 2, j + 1] - hg[i, j + 1], hg[i + 1, j + 2] - hg[i + 1, j]).magnitude / (2f * LandCell);
                    float cx = LandX0 + i * LandCell, cz = LandZ0 + j * LandCell;
                    col[i, j] = LandColor(cx, cz, h - BaseAt(cx, cz), slope, out rs[i, j]);
                }
            });
            var trees = FarTreeSet();
            Color32 hazeRaw = (Color32)L("b9cde0");
            const int CH = 24;
            int stride = CH + 1;
            var vix = new int[2 * stride * stride];
            int chunks = 0, farTrees = 0;
            for (int ci = 0; ci < nx; ci += CH)
                for (int cj = 0; cj < nz; cj += CH)
                {
                    var mb = new MB();
                    for (int k = 0; k < vix.Length; k++) vix[k] = -1;
                    var verts = new List<Vector3>();
                    var tris = new List<int>();
                    var cix = new Dictionary<int, int>();
                    void Corner(int i, int j)
                    {
                        int key = i * (nz + 1) + j;
                        if (!cix.TryGetValue(key, out int v))
                        {
                            cix[key] = v = verts.Count;
                            verts.Add(new Vector3(LandX0 + i * LandCell, hg[i + 1, j + 1], LandZ0 + j * LandCell));
                        }
                        tris.Add(v);
                    }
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
                            float mx = x0 + LandCell * 0.5f, mz = z0 + LandCell * 0.5f;
                            if (Fine(mx, mz) || InMountain(mx, mz)) continue; // the town's own ground is there
                            int s = Mathf.Max(Mathf.Max(rs[i, j], rs[i, j + 1]), Mathf.Max(rs[i + 1, j + 1], rs[i + 1, j])) > 0.03f ? 1 : 0;
                            int a = Vx(i, j, s), b = Vx(i, j + 1, s), c = Vx(i + 1, j + 1, s), d = Vx(i + 1, j, s);
                            mb.Sub(s);
                            mb.Quad(a, b, c, d);
                            // an apron where the fine ground begins
                            void Apron(int va, int vb) => mb.Quad(va, vb, mb.Vert(mb.V[vb] + Vector3.down * 0.8f, mb.N[vb], mb.UV[vb],
                                mb.C[vb]),
                                mb.Vert(mb.V[va] + Vector3.down * 0.8f, mb.N[va], mb.UV[va], mb.C[va]));
                            if (Fine(mx - LandCell, mz)) Apron(b, a);
                            if (Fine(mx + LandCell, mz)) Apron(d, c);
                            if (Fine(mx, mz + LandCell)) Apron(c, b);
                            if (Fine(mx, mz - LandCell)) Apron(a, d);
                            if (hullD.At(mx, mz) > 32f || ShoreDist(mx, mz) < -30f) continue;
                            Corner(i, j);
                            Corner(i, j + 1);
                            Corner(i + 1, j + 1);
                            Corner(i, j);
                            Corner(i + 1, j + 1);
                            Corner(i + 1, j);
                        }
                    if (tris.Count > 0) LandCollider(root, verts, tris);
                    // the far forest on this chunk: one candidate per 8 m cell, kept by the forest's density
                    mb.Sub(1);
                    float cx0 = LandX0 + ci * LandCell, cz0 = LandZ0 + cj * LandCell;
                    for (float gx = Mathf.Ceil(cx0 / 8f) * 8f; gx < cx0 + CH * LandCell && gx < LandX1; gx += 8f)
                        for (float gz = Mathf.Ceil(cz0 / 8f) * 8f; gz < cz0 + CH * LandCell && gz < LandZ1; gz += 8f)
                        {
                            int ix = Mathf.RoundToInt(gx / 8f), iz = Mathf.RoundToInt(gz / 8f);
                            float x = gx + (Hash01(ix, iz, 1) - 0.5f) * 7f, z = gz + (Hash01(ix, iz, 2) - 0.5f) * 7f;
                            if (hullD.At(x, z) < 26f || ShoreDist(x, z) < 18f || InView(x, z)) continue;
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
                    if (chunks % 6 == 0) yield return null;
                }
            Trail(root);
            LookoutDeck(root);
            Debug.Log("[TF] land: " + chunks + " chunks, " + farTrees + " far trees");
        }

        static void LandCollider(Transform root, List<Vector3> verts, List<int> tris)
        {
            var mesh = new Mesh { name = "landcol" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("LandCollider");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<GroundMark>();
        }

        /// <summary>The town ends here: a wall nobody sees, a few metres up the first hills and a few steps out in the water. The quay
        /// and the breeding station have rails of their own.</summary>
        static void Limits(Transform root)
        {
            float F(float x, float z) => Mathf.Min(9f - hullD.At(x, z), ShoreDist(x, z) + 5f);
            const float C = 8f;
            int nx = (int)((MapX1 - MapX0) / C), nz = (int)((MapZ1 - MapZ0) / C);
            var v = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) v[i, j] = F(MapX0 + i * C, MapZ0 + j * C);
            var mesh = new List<Vector3>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    float x = MapX0 + i * C, z = MapZ0 + j * C;
                    if (OwnRails(x + C * 0.5f, z + C * 0.5f)) continue;
                    // where the line between inside and outside crosses this square
                    float a = v[i, j], b = v[i + 1, j], c = v[i + 1, j + 1], d = v[i, j + 1];
                    var p = new List<Vector2>();
                    void Side(float s, float t, float x0, float z0, float x1, float z1)
                    {
                        if (s > 0 == t > 0) return;
                        float k = s / (s - t);
                        p.Add(new Vector2(Mathf.Lerp(x0, x1, k), Mathf.Lerp(z0, z1, k)));
                    }
                    Side(a, b, x, z, x + C, z);
                    Side(b, c, x + C, z, x + C, z + C);
                    Side(c, d, x + C, z + C, x, z + C);
                    Side(d, a, x, z + C, x, z);
                    for (int k = 0; k + 1 < p.Count; k += 2)
                    {
                        float y = LandH(p[k].x, p[k].y);
                        Vector3 u = new Vector3(p[k].x, y - 12f, p[k].y), w = new Vector3(p[k + 1].x, y - 12f, p[k + 1].y), up = Vector3.up
                            * 60f;
                        mesh.AddRange(new[] { u, u + up, w + up, u, w + up, w, w + up, u + up, u, w, w + up, u });
                    }
                }
            var m = new Mesh { name = "limits", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(mesh);
            var ix = new int[mesh.Count];
            for (int i = 0; i < ix.Length; i++) ix[i] = i;
            m.SetTriangles(ix, 0);
            var go = new GameObject("TownEdge");
            go.transform.SetParent(root, false);
            go.layer = Layers.PlayerBlock;
            go.AddComponent<MeshCollider>().sharedMesh = m;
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

        // ------------------------------------------------------------------ rocks, logs and stumps in the groves
        static void WoodThings(Transform root, List<Vector3> trees)
        {
            var pr = new System.Random(4321);
            float Rf() => (float)pr.NextDouble();
            var mb = new MB();
            for (int i = 0, n = 0; i < 900 && n < 120 && trees.Count > 0; i++)
            {
                var t = trees[pr.Next(trees.Count)];
                float a = Rf() * 6.283f, x = t.x + Mathf.Cos(a) * (2.2f + Rf() * 2f), z = t.z + Mathf.Sin(a) * (2.2f + Rf() * 2f),
                    yaw = Rf() * 360f;
                int kind = pr.Next(3), seed = pr.Next();
                float s = 0.5f + Rf() * 0.8f, len = 2.6f + Rf() * 2f, r = 0.22f + Rf() * 0.14f;
                if (TrailDist(x, z) < 4f || InView(x, z) || StreetGap(x, z) < 3f || !Free(Around(x, z, kind == 1 ? len * 0.6f : 1.2f))
                    || OnBorder(x, z, 1.5f)) continue;
                n++;
                if (kind == 0)
                {
                    var p = new Vector3(x, LandY(x, z) + s * 0.2f, z);
                    mb.Push(p, Quaternion.Euler(0, yaw, 0));
                    Boulder(mb, s, new System.Random(seed));
                    mb.Pop();
                    Solid(p + Vector3.up * s * 0.15f, new Vector3(s * 2.2f, s * 1.3f, s * 1.7f), yaw);
                }
                else if (kind == 1)
                {
                    var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward * len * 0.5f;
                    Vector3 p = G3(x + dir.x, z + dir.z), q = G3(x - dir.x, z - dir.z), m = (p + q) * 0.5f + Vector3.up * r * 0.7f;
                    mb.Push(m, Quaternion.LookRotation(p - q) * Quaternion.Euler(90, 0, 0));
                    mb.Cylinder(new Vector3(0, -len * 0.5f, 0), len, r, r * 0.9f, 7, C("7a5a3e"));
                    mb.Cylinder(new Vector3(0, len * 0.5f - 0.02f, 0), 0.03f, r * 0.86f, r * 0.86f, 7, C("c8a878"));
                    mb.Cylinder(new Vector3(0, -len * 0.5f - 0.01f, 0), 0.03f, r * 0.96f, r * 0.96f, 7, C("c8a878"));
                    mb.Pop();
                    Solid(m, new Vector3(r * 2f, r * 2f, len), yaw);
                }
                else
                {
                    var p = G3(x, z, -0.1f);
                    mb.Cylinder(p, 0.55f, r * 1.25f, r, 8, C("7a5a3e"));
                    mb.Cylinder(p + Vector3.up * 0.55f, 0.02f, r * 0.94f, r * 0.94f, 8, C("c8a878"));
                    Solid(p + Vector3.up * 0.3f, new Vector3(r * 2f, 0.6f, r * 2f));
                }
            }
            foreach (var c in mb.Cells(60f)) EnvArt.Obj("WoodRocks", c, root, Vector3.zero, 0, false);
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
                float w = trail[i].y < 332f ? 1.0f : 0.85f;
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
            foreach (var fx in new[] { 4.4f, 11.6f })
            {
                for (float z = 299f; z <= 332.1f; z += 3f)
                {
                    var a = G3(fx, z);
                    var b = G3(fx, z + 3f);
                    mb.Box(a + Vector3.up * 0.45f, new Vector3(0.12f, 1.1f, 0.12f), wood);
                    if (z + 3f > 332.1f) continue;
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
                if (trail[i].y < 336f || run < 18f) continue;
                run = 0f;
                var t = (trail[Mathf.Min(trail.Count - 1, i + 1)] - trail[i - 1]).normalized;
                var p2 = trail[i] + new Vector2(t.y, -t.x) * 1.5f;
                var p = new Vector3(p2.x, LandY(p2.x, p2.y), p2.y);
                mb.Box(p + Vector3.up * 0.45f, new Vector3(0.1f, 0.9f, 0.1f), wood);
                mb.Box(p + Vector3.up * 0.78f, new Vector3(0.11f, 0.12f, 0.11f), C("ffd040"));
            }
            // the trailhead: a sign on two posts by the pavement
            var sp = G3(12.1f, 298.8f);
            foreach (var dx in new[] { -1.15f, 1.15f }) mb.Box(sp + new Vector3(dx, 1.1f, 0.04f), new Vector3(0.12f, 2.2f, 0.12f), wood);
            EnvArt.Obj("Trail", mb, root, Vector3.zero, 0, false);
            Solid(sp + new Vector3(0, 1.1f, 0.04f), new Vector3(2.5f, 2.2f, 0.15f));
            SignBoard(root, "WILDWOOD TRAIL", sp + new Vector3(0, 1.85f, -0.04f), 180, new Vector2(2.4f, 0.55f), C("3a6a3a"), C("f4e8c8"),
                H("fff8e0"), 0.3f);
            SignBoard(root, "Harbour View lookout · 120 m", sp + new Vector3(0, 1.27f, -0.04f), 180, new Vector2(2.4f, 0.32f), C("f4e8c8"),
                C("3a6a3a"), H("2a4a2a"), 0.17f);
        }

        // ------------------------------------------------------------------ the lookout
        static void LookoutDeck(Transform root)
        {
            const float cx = 7f, cz = 385f, w = 9f, dpt = 4.5f;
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
            SignBoard(root, "lookout · " + Mathf.RoundToInt(LandY(Lookout.x, Lookout.y) - SeaY) + " m above the sea",
                sp + new Vector3(0.1f, 1.28f, 0), 90, new Vector2(1.9f, 0.26f), C("f4e8c8"), C("3a6a3a"), H("2a4a2a"), 0.14f);
        }
    }
}

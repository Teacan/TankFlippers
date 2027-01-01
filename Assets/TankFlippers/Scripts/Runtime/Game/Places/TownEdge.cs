using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What grows in and round the town: trees in the back gardens, groves and hedgerows in the open country between the suburbs,
    /// fields, undergrowth, and the edge of the forest on the first hills.</summary>
    public static partial class Locations
    {
        static readonly List<Vector3> treeSpots = new List<Vector3>();

        /// <summary>A tree for the open country: big pack pines and broadleaves, or the procedural ones.</summary>
        static MB BeltTree(System.Random rng)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Tree(r.NextDouble() < 0.45 ? NatureArt.Kind.Pine : NatureArt.Kind.Round, r, false, 1.05f);
            if (pk != null) return pk;
            return r.NextDouble() < 0.3 ? Maple(r) : Tree(r);
        }

        /// <summary>A spot on the edge of the settled land, `off` metres out into the hills (and not in the sea).</summary>
        static bool EdgeSpot(System.Random r, float off, out float x, out float z)
        {
            x = z = 0;
            // (every piece of the line as often as it is long)
            float all = 0;
            for (int i = 0; i + 1 < LandPoly.Length; i++) all += (LandPoly[i + 1] - LandPoly[i]).magnitude;
            float s = (float)r.NextDouble() * all;
            for (int i = 0; i + 1 < LandPoly.Length; i++)
            {
                Vector2 a = LandPoly[i], d = LandPoly[i + 1] - a;
                float l = d.magnitude;
                if (s > l) { s -= l; continue; }
                Vector2 u = d / l, p = a + u * s + new Vector2(-u.y, u.x) * off; // (the hills lie on the left of the line)
                x = p.x;
                z = p.y;
                return ShoreDist(x, z) > 10f && hullD.At(x, z) > off - 6f && x > MapX0 && x < MapX1;
            }
            return false;
        }

        static float FieldGap(float x, float z)
        {
            float best = 99f;
            foreach (var f in FieldTab)
                best = Mathf.Min(best, Box2.Of(new Vector3(f.x, 0, f.z), f.yaw, -f.w * 0.5f, f.w * 0.5f, -f.d * 0.5f, f.d * 0.5f).Dist(x,
                    z));
            return best;
        }

        /// <summary>The fields between the core and the suburbs: rows of crops with a track round them.</summary>
        static void Fields(Transform root)
        {
            var r = new System.Random(77);
            float Rf() => (float)r.NextDouble();
            string[] soil = { "a98a5c", "8a6a48", "b0a060", "a08050", "9a7a50", "b09a58" },
                crop = { "e8c84a", "6aa83a", "d8b850", "7ab84a", "b8d060", "8ac040" };
            for (int i = 0; i < FieldTab.Length; i++)
            {
                var f = FieldTab[i];
                var b = Box2.Of(new Vector3(f.x, 0, f.z), f.yaw, -f.w * 0.5f, f.w * 0.5f, -f.d * 0.5f, f.d * 0.5f);
                var mb = new MB { keepFlush = true };
                Color32 earth = C(soil[i]), leaf = C(crop[i]);
                // the ground of the field lies on the land
                int nx = Mathf.CeilToInt(f.w / 3f), nz = Mathf.CeilToInt(f.d / 3f), first = mb.VertCount;
                for (int j = 0; j <= nx; j++)
                    for (int k = 0; k <= nz; k++)
                    {
                        var p = b.P(-b.hx + 2f * b.hx * j / nx, -b.hz + 2f * b.hz * k / nz);
                        bool rim = j == 0 || k == 0 || j == nx || k == nz;
                        mb.Vert(new Vector3(p.x, LandY(p.x, p.y) + (rim ? -0.05f : 0.05f), p.y), Vector3.up, Vector2.zero,
                            Mats.Shade(earth, 0.92f + 0.14f * Rf()));
                    }
                for (int j = 0; j < nx; j++)
                    for (int k = 0; k < nz; k++)
                    {
                        int a = first + j * (nz + 1) + k;
                        mb.Quad(a, a + 1, a + nz + 2, a + nz + 1);
                    }
                // rows of plants: one long ridge each, ragged on top
                float high = i % 3 == 0 ? 0.85f : i % 3 == 1 ? 0.4f : 0.6f;
                for (float x = -b.hx + 1.6f; x < b.hx - 1.2f; x += 1.7f)
                {
                    int prev = -1;
                    for (float z = -b.hz + 1.6f; z < b.hz - 1.4f; z += 1.5f)
                    {
                        var p = b.P(x, z);
                        var side = b.R * (0.42f + 0.16f * Rf());
                        float y = LandY(p.x, p.y), h = high * (0.75f + 0.5f * Rf());
                        var n0 = new Vector3(-b.R.x, 0.7f, -b.R.y).normalized;
                        var n1 = new Vector3(b.R.x, 0.7f, b.R.y).normalized;
                        var c = Mats.Shade(leaf, 0.85f + 0.25f * Rf());
                        int v = mb.Vert(new Vector3(p.x - side.x, y - 0.02f, p.y - side.y), n0, Vector2.zero, Mats.Shade(c, 0.6f));
                        mb.Vert(new Vector3(p.x, y + h, p.y), n0, Vector2.zero, c);
                        mb.Vert(new Vector3(p.x, y + h, p.y), n1, Vector2.zero, c);
                        mb.Vert(new Vector3(p.x + side.x, y - 0.02f, p.y + side.y), n1, Vector2.zero, Mats.Shade(c, 0.6f));
                        if (prev >= 0)
                        {
                            mb.Quad(prev, v, v + 1, prev + 1);
                            mb.Quad(prev + 2, v + 2, v + 3, prev + 3);
                        }
                        prev = v;
                    }
                }
                EnvArt.Obj("Field", mb, root, Vector3.zero, 0, false);
                taken.Add(b.Grown(1f));
            }
        }

        /// <summary>Small plants all over the town (<see cref="NatureArt"/>): bushes and wildflowers
        /// in the gaps between lots, mushrooms and ferns under the trees, logs, stumps and thickets in the groves.
        /// Pure decoration (no colliders), from its own Random.</summary>
        static System.Collections.IEnumerator Undergrowth(System.Random r)
        {
            float Rf() => (float)r.NextDouble();
            bool Open(float x, float z, float m) => Free(Around(x, z, m)) && !InsideRoom(x, z) && Clear(new Vector3(x, 0, z));
            // (most of it where people are: beside the streets)
            bool Spot(out float x, out float z)
            {
                x = MapX0 + 60f + Rf() * (MapX1 - MapX0 - 120f);
                z = CoastZ - 10f + Rf() * (430f - CoastZ);
                float gap = StreetGap(x, z);
                return hullD.At(x, z) < 4f && ShoreDist(x, z) > 9f && gap > 0.6f && (gap < 23f || Rf() < 0.2f) && !InMountain(x, z);
            }
            int bushes = 0;
            for (int i = 0; i < 60000 && bushes < 3400; i++)
            {
                if (!Spot(out float x, out float z) || !Open(x, z, 0.7f)) continue;
                if (i % 3 != 0 && Mown(x, z)) continue; // (somebody looks after the gardens)
                var p = G3(x, z, -0.05f);
                NatureArt.Bush(Plot(p), r, p);
                // rarely alone
                for (int k = 0, n = r.Next(3); k < n; k++)
                {
                    var q = G3(p + Quaternion.Euler(0, Rf() * 360f, 0) * Vector3.forward * (0.7f + Rf() * 0.5f), -0.05f);
                    if (Open(q.x, q.z, 0.4f)) NatureArt.Bush(Plot(q), r, q, 0.55f + Rf() * 0.25f);
                }
                for (int k = 0, n = r.Next(4); k < n; k++)
                {
                    var q = G3(p + new Vector3(Rf() - 0.5f, 0, Rf() - 0.5f) * 2.4f, -0.02f);
                    if (r.NextDouble() < 0.5) NatureArt.Flower(Plot(q).low, r, q);
                    else NatureArt.GrassClump(Plot(q).low, r, q, true);
                }
                taken.Add(Around(x, z, 0.5f));
                bushes++;
                if (bushes % 120 == 0) yield return null;
            }
            // wildflower meadows and grass in the open gaps
            for (int i = 0, placed = 0; i < 60000 && placed < 9000; i++)
            {
                if (!Spot(out float x, out float z) || !Open(x, z, 0.15f)) continue;
                if (i % 5 != 0 && Mown(x, z)) continue;
                var p = G3(x, z, -0.02f);
                if (r.NextDouble() < 0.18) NatureArt.Flower(Plot(p).low, r, p);
                else NatureArt.GrassClump(Plot(p).low, r, p);
                placed++;
                if (placed % 500 == 0) yield return null;
            }
            yield return null;
            // under the trees: mushrooms, ferns, the odd stump
            foreach (var t in treeSpots)
            {
                if (r.NextDouble() < 0.45) continue;
                for (int k = 0, n = 1 + r.Next(3); k < n; k++)
                {
                    float a = Rf() * Mathf.PI * 2f, d = 0.45f + Rf() * 0.9f;
                    var p = G3(t + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), -0.02f);
                    if (InsideRoom(p.x, p.z) || TrailDist(p.x, p.z) < 1.4f) continue;
                    if (r.NextDouble() < 0.6) NatureArt.Mushroom(Plot(p).low, r, p);
                    else NatureArt.GrassClump(Plot(p).low, r, p, true);
                }
            }
            // the edge of the forest: thickets, logs and stumps, mushrooms, tall grass
            for (int i = 0; i < 2200; i++)
            {
                if (i % 500 == 0) yield return null;
                if (!EdgeSpot(r, Rf() * 18f - 4f, out float x, out float z)) continue;
                if (TrailDist(x, z) < 1.6f || StreetGap(x, z) < 1f || !Free(Around(x, z, 0.5f))) continue;
                var p = G3(x, z, -0.12f);
                double k = r.NextDouble();
                if (k < 0.3) NatureArt.Bush(Plot(p), r, p, 1.25f);
                else if (k < 0.36) NatureArt.Log(Plot(p), r, p);
                else if (k < 0.5) NatureArt.Mushroom(Plot(p).low, r, p);
                else if (k < 0.62) NatureArt.Flower(Plot(p).low, r, p);
                else NatureArt.GrassClump(Plot(p).low, r, p, k > 0.85);
            }
            // the meadow below the lookout
            for (int i = 0; i < 1200; i++)
            {
                float x = ViewFrom.x - 50f + Rf() * 100f, z = 336f + Rf() * 46f;
                if (!InView(x, z) || TrailDist(x, z) < 1.4f || !Free(Around(x, z, 0.3f))) continue;
                var p = G3(x, z, -0.02f);
                if (r.NextDouble() < 0.3) NatureArt.Flower(Plot(p).low, r, p);
                else NatureArt.GrassClump(Plot(p).low, r, p, r.NextDouble() < 0.2);
            }
        }

        static System.Collections.IEnumerator Forest(Transform root, System.Random rng)
        {
            float Rf() => (float)rng.NextDouble();
            treeSpots.Clear();
            Fields(root);
            yield return null;
            // trees in the back gardens and the gaps between lots (with trunks you bump into)
            int placed = 0;
            for (int i = 0; i < 16000 && placed < 760; i++)
            {
                float x = MapX0 + 60f + Rf() * (MapX1 - MapX0 - 120f), z = CoastZ + Rf() * (380f - CoastZ), gap = StreetGap(x, z);
                if (gap < 2f || gap > 34f || hullD.At(x, z) > -2f || ShoreDist(x, z) < 12f || !Free(Around(x, z, 1.2f))
                    || OnBorder(x, z, 0.9f) || InsideRoom(x, z) || InMountain(x, z) || TrailDist(x, z) < 3f) continue;
                var p = G3(x, z, -0.08f);
                Put(Rf() < 0.3f ? Maple(rng) : Tree(rng), p, Rf() * 360f);
                Solid(p + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
                taken.Add(Around(x, z, 0.9f));
                treeSpots.Add(p);
                placed++;
                if (placed % 60 == 0) yield return null;
            }
            // groves in the open country, single trees between them, and the edge of the forest
            var wood = new List<Vector3>();
            for (int i = 0; i < 26000 && wood.Count < 1900; i++)
            {
                float x, z;
                bool edge = i % 4 == 0;
                if (edge) { if (!EdgeSpot(rng, Rf() * 30f - 5f, out x, out z)) continue; }
                else
                {
                    x = MapX0 + 60f + Rf() * (MapX1 - MapX0 - 120f);
                    z = -330f + Rf() * 740f;
                    if (Rf() > Grove(x, z) && Rf() > 0.05f) continue;
                    if (hullD.At(x, z) > 4f) continue;
                }
                long key = NearKey(x * 5.5f, z * 5.5f); // (one in every three metres)
                if (woodSpots.Contains(key) || StreetGap(x, z) < 4f || !edge && StreetGap(x, z) < 9f || ShoreDist(x, z) < 14f
                    || FieldGap(x, z) < 4f
                    || InView(x, z) || TrailDist(x, z) < 3f || OnBorder(x, z, 1.5f) || Mown(x, z) || InMountain(x, z)
                    || Vector2.Distance(new Vector2(x, z), Lookout) < 12f || !Free(Around(x, z, 1.3f))) continue;
                woodSpots.Add(key);
                var p = G3(x, z, -0.12f);
                Put(BeltTree(rng), p, Rf() * 360f);
                if (hullD.At(x, z) < 12f) Solid(p + Vector3.up * 1.1f, new Vector3(0.4f, 2.2f, 0.4f));
                wood.Add(p);
                treeSpots.Add(p);
                if (wood.Count % 60 == 0) yield return null;
            }
            WoodThings(root, wood);
            yield return null;
            // and on the mountain with the Sea Life in it
            if (TownJobs)
            {
                int n = 0;
                foreach (var p in SeaCave.I.Trees())
                {
                    Put(BeltTree(rng), p - Vector3.up * 0.3f, Rf() * 360f);
                    if (++n % 60 == 0) yield return null;
                }
            }
            yield return Undergrowth(new System.Random(rng.Next()));
            yield return null;
            // the land beyond: meadows, foothills and mountains
            yield return Land(root);
            Debug.Log("[TF] trees: " + placed + " in town, " + wood.Count + " in the country");
        }
    }
}

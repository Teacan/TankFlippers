using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Beyond the last house: back gardens, undergrowth and forest.</summary>
    public static partial class Locations
    {
        // ------------------------------------------------------------------ the world beyond: back gardens, forest and hills
        static readonly List<Vector3> treeSpots = new List<Vector3>();
        static float ZLo => TownJobs ? CoastZ + 7f : -76f;
        static float BeltLo => TownJobs ? CoastZ - 2f : -106f;

        /// <summary>A spot behind the eastern town limit (u = 0..1 along it, off = metres behind it), round its corner by the zoo
        /// too.</summary>
        static void EastBelt(float u, float off, out float x, out float z)
        {
            float top = HillZ0 + 28f, a = TownJobs ? SouthZ1 - BeltLo : 0f, b = TownJobs ? SouthX1 - HillX1 : 0f, c = top - BeltLo - a;
            float s = u * (a + b + c);
            if (s < a) { x = SouthX1 + off; z = BeltLo + s; }
            else if (s < a + b) { x = HillX1 + (s - a); z = SouthZ1 + off; }
            else { x = HillX1 + off; z = BeltLo + a + (s - a - b); }
        }

        /// <summary>A tree for the belt round the town: big pack pines and broadleaves, or the procedural ones.</summary>
        static MB BeltTree(System.Random rng)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Tree(r.NextDouble() < 0.55 ? NatureArt.Kind.Pine : NatureArt.Kind.Round, r, false, 1.05f);
            if (pk != null) return pk;
            return r.NextDouble() < 0.3 ? Maple(r) : Tree(r);
        }

        /// <summary>Small plants all over the town (<see cref="NatureArt"/>): bushes and wildflowers
        /// in the gaps between lots, mushrooms and ferns under the trees, logs, stumps and thickets in the belt.
        /// Pure decoration (no colliders), from its own Random.</summary>
        static System.Collections.IEnumerator Undergrowth(System.Random r)
        {
            float Rf() => (float)r.NextDouble();
            bool Open(float x, float z, float m) => Free(MM(x - m, z - m, x + m, z + m)) && !InsideRoom(x, z)
                && Clear(new Vector3(x, 0, z));
            // bushes, often with a few flowers and grass round them
            int bushes = 0;
            for (int i = 0; i < 30000 && bushes < (TownJobs ? 2600 : 1100); i++)
            {
                float x = HillX0 + 3f + Rf() * (EastX(ZLo) - HillX0 - 6f), z = ZLo + Rf() * (HillZ0 - 4f - ZLo);
                if (x > EastX(z) - 3f || !Open(x, z, 0.7f)) continue;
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
                taken.Add(MM(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f));
                bushes++;
                if (bushes % 120 == 0) yield return null;
            }
            // wildflower meadows and grass in the open gaps
            for (int i = 0, placed = 0; i < 36000 && placed < (TownJobs ? 8000 : 4200); i++)
            {
                float x = HillX0 + 3f + Rf() * (EastX(ZLo) - HillX0 - 6f), z = ZLo + Rf() * (HillZ0 - 4f - ZLo);
                if (x > EastX(z) - 3f || !Open(x, z, 0.15f)) continue;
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
                    if (InsideRoom(p.x, p.z)) continue;
                    if (r.NextDouble() < 0.6) NatureArt.Mushroom(Plot(p).low, r, p);
                    else NatureArt.GrassClump(Plot(p).low, r, p, true);
                }
            }
            // the belt round the town: thickets, logs and stumps, mushrooms, tall grass
            for (int i = 0; i < 2600; i++)
            {
                float x, z;
                int band = i % 4;
                if (i % 500 == 0) yield return null;
                if (band == 0 && !TownJobs) { x = HillX0 - 23f + Rf() * 410f; z = -80f - Rf() * 22f; }
                else if (band <= 1) { x = HillX0 - 23f + Rf() * 410f; z = HillZ0 + 4f + Rf() * 20f; }
                else if (band == 2) { x = HillX0 - 2f - Rf() * 20f; z = BeltLo + Rf() * (HillZ0 + 28f - BeltLo); }
                else EastBelt(Rf(), 2f + Rf() * 20f, out x, out z);
                var p = new Vector3(x, BeltY(x, z), z);
                double k = r.NextDouble();
                if (TrailDist(x, z) < 1.6f) continue;
                if (k < 0.3) NatureArt.Bush(Plot(p), r, p, 1.25f);
                else if (k < 0.36) NatureArt.Log(Plot(p), r, p);
                else if (k < 0.5) NatureArt.Mushroom(Plot(p).low, r, p);
                else if (k < 0.62) NatureArt.Flower(Plot(p).low, r, p);
                else NatureArt.GrassClump(Plot(p).low, r, p, k > 0.85);
            }
        }

        static System.Collections.IEnumerator Forest(Transform root, System.Random rng)
        {
            treeSpots.Clear();
            // trees in the back gardens and the gaps between lots (inside the town: with trunks you bump into)
            int placed = 0;
            for (int i = 0; i < 7000 && placed < (TownJobs ? 900 : 360); i++)
            {
                float x = HillX0 + 3f + (float)rng.NextDouble() * (EastX(ZLo) - HillX0 - 6f),
                    z = ZLo + (float)rng.NextDouble() * (HillZ0 - 4f - ZLo);
                var r = MM(x - 1.2f, z - 1.2f, x + 1.2f, z + 1.2f);
                if (x > EastX(z) - 3f || !Free(r) || InsideRoom(x, z)) continue;
                var p = G3(x, z, -0.08f);
                Put(rng.NextDouble() < 0.3 ? Maple(rng) : Tree(rng), p, (float)rng.NextDouble() * 360f);
                Solid(p + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
                taken.Add(MM(x - 0.9f, z - 0.9f, x + 0.9f, z + 0.9f));
                treeSpots.Add(p);
                placed++;
                if (placed % 60 == 0) yield return null;
            }
            // a dense belt round the town limits
            for (int i = 0; i < (TownJobs ? 580 : 320); i++)
            {
                float x, z;
                int band = i % 4;
                if (band == 0 && !TownJobs)
                {
                    x = HillX0 - 23f + (float)rng.NextDouble() * 410f;
                    z = -80f - (float)rng.NextDouble() * 26f;
                }
                else if (band == 0)
                {
                    x = HillX0 - 23f + (float)rng.NextDouble() * 410f;
                    z = HillZ0 + 4f + (float)rng.NextDouble() * 24f;
                }
                else if (band == 1 || band == 2)
                {
                    x = HillX0 - 2f - (float)rng.NextDouble() * 24f;
                    z = BeltLo + (float)rng.NextDouble() * (HillZ0 + 28f - BeltLo);
                }
                else
                {
                    EastBelt((float)rng.NextDouble(), 2f + (float)rng.NextDouble() * 24f, out x, out z);
                }
                if (i % 60 == 0) yield return null;
                var tree = BeltTree(rng);
                float yaw = (float)rng.NextDouble() * 360f;
                // the meadow below the lookout and the trail stay open; on the hill the trees stand on the slope and
                // (inside the town limits) have trunks you bump into
                if (InView(x, z) || TrailDist(x, z) < 3f || OnBorder(x, z)) continue;
                var p = new Vector3(x, BeltY(x, z), z);
                Put(tree, p, yaw);
                if (z > HillZ0) beltSpots.Add(new Vector2(x, z));
                if (z > HillZ0 && x > HillX0 + 0.5f && x < HillX1 - 0.5f) Solid(p + Vector3.up * 1.1f, new Vector3(0.4f, 2.2f, 0.4f));
            }
            yield return null;
            yield return Undergrowth(new System.Random(rng.Next()));
            yield return null;
            // the land beyond: the forest hill, foothills and mountains (they replaced the old horizon hills)
            Land(root);
        }
    }
}

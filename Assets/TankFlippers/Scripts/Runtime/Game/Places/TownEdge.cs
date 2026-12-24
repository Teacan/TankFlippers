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

        /// <summary>A tree for the belt round the town: big pack pines and broadleaves, or the procedural ones.</summary>
        static MB BeltTree(System.Random rng)
        {
            var r = new System.Random(rng.Next());
            var pk = NatureArt.Tree(r.NextDouble() < 0.55 ? NatureArt.Kind.Pine : NatureArt.Kind.Round, r, false, 1.05f);
            if (pk != null) return pk;
            return r.NextDouble() < 0.3 ? Maple(r) : Tree(r);
        }

        /// <summary>The nature pack's small plants all over the town (nothing without the pack): bushes and wildflowers
        /// in the gaps between lots, mushrooms and ferns under the trees, logs, stumps and thickets in the belt.
        /// Pure decoration (no colliders), from its own Random.</summary>
        static void Undergrowth(System.Random r)
        {
            if (!NatureArt.HasPlants) return;
            float Rf() => (float)r.NextDouble();
            bool Open(float x, float z, float m) => Free(MM(x - m, z - m, x + m, z + m)) && !InsideRoom(x, z)
                && Clear(new Vector3(x, 0, z));
            // bushes, often with a few flowers and grass round them
            int bushes = 0;
            for (int i = 0; i < 18000 && bushes < (TownJobs ? 1500 : 650); i++)
            {
                float x = HillX0 + 3f + Rf() * (HillX1 - HillX0 - 6f), z = ZLo + Rf() * (HillZ0 - 4f - ZLo);
                if (!Open(x, z, 0.7f)) continue;
                var p = G3(x, z, -0.05f);
                NatureArt.Bush(Chunk(p), r, p);
                for (int k = 0, n = r.Next(4); k < n; k++)
                {
                    var q = G3(p + new Vector3(Rf() - 0.5f, 0, Rf() - 0.5f) * 2.4f, -0.02f);
                    if (r.NextDouble() < 0.5) NatureArt.Flower(Chunk(q), r, q);
                    else NatureArt.GrassClump(Chunk(q), r, q, true);
                }
                taken.Add(MM(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f));
                bushes++;
            }
            // wildflower meadows and grass in the open gaps
            for (int i = 0, placed = 0; i < 36000 && placed < (TownJobs ? 8000 : 4200); i++)
            {
                float x = HillX0 + 3f + Rf() * (HillX1 - HillX0 - 6f), z = ZLo + Rf() * (HillZ0 - 4f - ZLo);
                if (!Open(x, z, 0.15f)) continue;
                var p = G3(x, z, -0.02f);
                if (r.NextDouble() < 0.18) NatureArt.Flower(Chunk(p), r, p);
                else NatureArt.GrassClump(Chunk(p), r, p);
                placed++;
            }
            // under the trees: mushrooms, ferns, the odd stump
            foreach (var t in treeSpots)
            {
                if (r.NextDouble() < 0.45) continue;
                for (int k = 0, n = 1 + r.Next(3); k < n; k++)
                {
                    float a = Rf() * Mathf.PI * 2f, d = 0.45f + Rf() * 0.9f;
                    var p = G3(t + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), -0.02f);
                    if (InsideRoom(p.x, p.z)) continue;
                    if (r.NextDouble() < 0.6) NatureArt.Mushroom(Chunk(p), r, p);
                    else NatureArt.GrassClump(Chunk(p), r, p, true);
                }
            }
            // the belt round the town: thickets, logs and stumps, mushrooms, tall grass
            for (int i = 0; i < 2600; i++)
            {
                float x, z;
                int band = i % 4;
                if (band == 0 && !TownJobs) { x = HillX0 - 23f + Rf() * 410f; z = -80f - Rf() * 22f; }
                else if (band <= 1) { x = HillX0 - 23f + Rf() * 410f; z = HillZ0 + 4f + Rf() * 20f; }
                else if (band == 2) { x = HillX0 - 2f - Rf() * 20f; z = BeltLo + Rf() * (HillZ0 + 28f - BeltLo); }
                else { x = HillX1 + 2f + Rf() * 20f; z = BeltLo + Rf() * (HillZ0 + 28f - BeltLo); }
                var p = new Vector3(x, BeltY(x, z), z);
                double k = r.NextDouble();
                if (TrailDist(x, z) < 1.6f) continue;
                if (k < 0.3) NatureArt.Bush(Chunk(p), r, p, 1.25f);
                else if (k < 0.36) NatureArt.Log(Chunk(p), r, p);
                else if (k < 0.5) NatureArt.Mushroom(Chunk(p), r, p);
                else if (k < 0.62) NatureArt.Flower(Chunk(p), r, p);
                else NatureArt.GrassClump(Chunk(p), r, p, k > 0.85);
            }
        }

        static System.Collections.IEnumerator Forest(Transform root, System.Random rng)
        {
            treeSpots.Clear();
            // trees in the back gardens and the gaps between lots (inside the town: with trunks you bump into)
            int placed = 0;
            for (int i = 0; i < 7000 && placed < (TownJobs ? 900 : 360); i++)
            {
                float x = HillX0 + 3f + (float)rng.NextDouble() * (HillX1 - HillX0 - 6f),
                    z = ZLo + (float)rng.NextDouble() * (HillZ0 - 4f - ZLo);
                var r = MM(x - 1.2f, z - 1.2f, x + 1.2f, z + 1.2f);
                if (!Free(r) || InsideRoom(x, z)) continue;
                var p = G3(x, z, -0.08f);
                Put(rng.NextDouble() < 0.3 ? Maple(rng) : Tree(rng), p, (float)rng.NextDouble() * 360f);
                Solid(p + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
                taken.Add(MM(x - 0.9f, z - 0.9f, x + 0.9f, z + 0.9f));
                treeSpots.Add(p);
                placed++;
                if (placed % 60 == 0) yield return null;
            }
            // a dense belt round the town limits
            for (int i = 0; i < (TownJobs ? 520 : 320); i++)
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
                    x = HillX1 + 2f + (float)rng.NextDouble() * 24f;
                    z = BeltLo + (float)rng.NextDouble() * (HillZ0 + 28f - BeltLo);
                }
                if (i % 60 == 0) yield return null;
                var tree = BeltTree(rng);
                float yaw = (float)rng.NextDouble() * 360f;
                // the meadow below the lookout and the trail stay open; on the hill the trees stand on the slope and
                // (inside the town limits) have trunks you bump into
                if (InView(x, z) || TrailDist(x, z) < 3f) continue;
                var p = new Vector3(x, BeltY(x, z), z);
                Put(tree, p, yaw);
                if (z > HillZ0) beltSpots.Add(new Vector2(x, z));
                if (z > HillZ0 && x > HillX0 + 0.5f && x < HillX1 - 0.5f) Solid(p + Vector3.up * 1.1f, new Vector3(0.4f, 2.2f, 0.4f));
            }
            yield return null;
            Undergrowth(new System.Random(rng.Next()));
            yield return null;
            // the land beyond: the forest hill, foothills and mountains (they replaced the old horizon hills)
            Land(root);
        }
    }
}

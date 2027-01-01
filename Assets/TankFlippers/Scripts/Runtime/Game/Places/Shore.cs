using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Where the town meets the sea: the water itself, the quay and piers of the harbour, the beach at Coral Cove.</summary>
    public static partial class Locations
    {
        /// <summary>The middle of the way into the yard of the breeding station (x).</summary>
        const float StationDrive = -226f;

        /// <summary>Here the way into the water is closed by rails of its own, not by the edge of the town.</summary>
        static bool OwnRails(float x, float z) => x > -66f && x < 166f && z < -150f && z > -204f || x > -266f && x < -202f && z < -374f;

        /// <summary>A wall nobody sees along some points (town space, y = the ground there).</summary>
        static void Barrier(Transform root, float height, params Vector3[] p)
        {
            for (int i = 1; i < p.Length; i++)
            {
                var d = p[i] - p[i - 1];
                var go = new GameObject("TownEdge");
                go.transform.SetParent(root, false);
                go.transform.localPosition = (p[i] + p[i - 1]) * 0.5f + Vector3.up * height * 0.5f;
                go.transform.localRotation = Quaternion.LookRotation(d);
                go.layer = Layers.PlayerBlock;
                go.AddComponent<BoxCollider>().size = new Vector3(0.3f, height + Mathf.Abs(d.y), d.magnitude + 0.3f);
            }
        }

        /// <summary>What is left of a rectangle without another one.</summary>
        static IEnumerable<Rect> Without(Rect a, Rect hole)
        {
            if (!a.Overlaps(hole)) { yield return a; yield break; }
            float x0 = Mathf.Max(a.xMin, hole.xMin), x1 = Mathf.Min(a.xMax, hole.xMax), z0 = Mathf.Max(a.yMin, hole.yMin),
                z1 = Mathf.Min(a.yMax, hole.yMax);
            if (x0 > a.xMin) yield return MM(a.xMin, a.yMin, x0, a.yMax);
            if (x1 < a.xMax) yield return MM(x1, a.yMin, a.xMax, a.yMax);
            if (z0 > a.yMin) yield return MM(x0, a.yMin, x1, z0);
            if (z1 < a.yMax) yield return MM(x0, z1, x1, a.yMax);
        }

        static Material sea;

        static System.Collections.IEnumerator Coast(Transform root, System.Random rng)
        {
            // the water: clear over the sand, deep blue further out
            if (sea == null)
            {
                sea = Mats.Water();
                sea.name = "Sea";
                sea.SetColor("_ShallowColor", new Color(0.36f, 0.86f, 0.88f, 0.42f));
                sea.SetColor("_DeepColor", new Color(0.05f, 0.38f, 0.60f, 0.97f));
                sea.SetFloat("_Density", 0.2f);
                sea.SetFloat("_WaveAmp", 0f);
                sea.SetFloat("_WaveFreq", 0.42f);
                sea.SetFloat("_Unit", 9f);
                sea.SetFloat("_Sea", 1f);
            }
            var w = new MB { keepFlush = true };
            const float Cell = 60f;
            for (float x = -900f; x < 900f; x += Cell)
                for (float z = -900f; z < -90f; z += Cell)
                {
                    if (seaD.At(Mathf.Clamp(x + Cell * 0.5f, -800f, 840f), Mathf.Max(z + Cell * 0.5f, -500f)) > Cell) continue;
                    // (none where the walk of the nursery lies lower than the waves)
                    foreach (var q in Without(new Rect(x, z, Cell, Cell), SeaHole))
                    {
                        int k = w.VertCount;
                        foreach (var p in new[] { new Vector2(q.xMin, q.yMin), new Vector2(q.xMin, q.yMax), q.max,
                            new Vector2(q.xMax, q.yMin) })
                            w.Vert(new Vector3(p.x, SeaY, p.y), Vector3.up, Vector2.one * 0.5f, new Color32(255, 255, 255, 0));
                        w.Quad(k, k + 1, k + 2, k + 3);
                    }
                }
            Mats.MakeObj("Sea", w.ToMesh("sea"), sea, root, false);
            // the land ends under water: its bottom goes on from there as far as the water does, or a line would show on the sea where it
            // stops
            var bed = new MB { keepFlush = true };
            const float Step = LandCell * 4f;
            var off = new[] { 0f, 30f, 200f, 900f + LandZ0 - 1f };
            int from = Mathf.CeilToInt((-900f - LandX0) / Step), across = Mathf.FloorToInt((900f - LandX0) / Step);
            for (int i = from; i <= across; i++)
                for (int j = 0; j < off.Length; j++)
                {
                    float x = LandX0 + i * Step, on = Mathf.Clamp(x, LandX0, LandX1), y = LandH(on, LandZ0);
                    bed.Vert(new Vector3(x, j == 0 ? y : Mathf.Min(y, SeaY - 5f), LandZ0 - off[j]), Vector3.up, new Vector2(x, off[j]),
                        (Color32)LandColor(on, LandZ0, y - BaseAt(on, LandZ0), 0f, out _));
                }
            for (int i = 0; i < across - from; i++)
                for (int j = 0; j + 1 < off.Length; j++)
                {
                    int k = i * off.Length + j;
                    bed.Quad(k + 1, k, k + off.Length, k + off.Length + 1);
                }
            Mats.MakeObj("SeaBed", bed.ToMesh("seabed"), landFlat, root, false);
            Harbour(root, rng);
            yield return null;
            Cove(root, rng);
            yield return null;
        }

        // ------------------------------------------------------------------ boats
        /// <summary>A small fishing boat: hull, deck, wheelhouse, mast (its keel at y = -0.55, bow at +z, 6.4 m long at size 1).</summary>
        static MB Boat(System.Random r, Color32 hull, float size = 1f, bool cabin = true)
        {
            var b = new MB { keepFlush = true };
            b.Push(Vector3.zero, Quaternion.identity, Vector3.one * size);
            const int N = 14;
            Color32 white = C("f6f2ea"), deck = C("c89a62"), red = C("b8483c"), steel = C("5a626c");
            // half its width at the rail and at the waterline, and the height of the rail, from stern to bow
            float Wd(float t) => 1.25f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Max(0f, t * 1.5f - 0.5f), 2.2f)), 0.75f)
                * Mathf.Lerp(0.86f, 1f, Mathf.Min(1f, t * 3f));
            float Hi(float t) => 0.72f + 0.55f * Mathf.Pow(t, 2.4f) + 0.08f * (1f - t);
            float Z(float t, float up) => Mathf.Lerp(-3.1f, 3.0f + up * 0.35f, t);
            for (int i = 0; i < N; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    float t0 = i / (float)N, t1 = (i + 1f) / N;
                    Vector3 P(float t, float w, float y, float up) => new Vector3(s * Wd(t) * w, y, Z(t, up));
                    void Q(Vector3 a, Vector3 c, Vector3 d, Vector3 e, Color32 col)
                    {
                        if (s > 0) b.QuadFace(a, c, d, e, col); else b.QuadFace(a, e, d, c, col);
                    }
                    Q(P(t0, 0.35f, -0.55f, -1f), P(t0, 0.82f, 0f, 0f), P(t1, 0.82f, 0f, 0f), P(t1, 0.35f, -0.55f, -1f), red);
                    Q(P(t0, 0.82f, 0f, 0f), P(t0, 0.99f, Hi(t0) - 0.2f, 0.7f), P(t1, 0.99f, Hi(t1) - 0.2f, 0.7f), P(t1, 0.82f, 0f, 0f),
                        hull);
                    Q(P(t0, 0.99f, Hi(t0) - 0.2f, 0.7f), P(t0, 1f, Hi(t0), 1f), P(t1, 1f, Hi(t1), 1f), P(t1, 0.99f, Hi(t1) - 0.2f, 0.7f),
                        white);
                    // the rail and the inner side
                    Q(P(t0, 1f, Hi(t0), 1f), P(t0, 0.9f, Hi(t0), 1f), P(t1, 0.9f, Hi(t1), 1f), P(t1, 1f, Hi(t1), 1f), deck);
                    Q(P(t0, 0.9f, Hi(t0), 1f), P(t0, 0.88f, 0.42f, 0.6f), P(t1, 0.88f, 0.42f, 0.6f), P(t1, 0.9f, Hi(t1), 1f),
                        Mats.Shade(white, 0.86f));
                    Q(P(t0, 0.88f, 0.42f, 0.6f), P(t0, 0f, 0.42f, 0.6f), P(t1, 0f, 0.42f, 0.6f), P(t1, 0.88f, 0.42f, 0.6f),
                        Mats.Shade(deck, i % 2 == 0 ? 0.95f : 0.88f));
                }
            // the stern
            b.QuadFace(new Vector3(-1.07f, Hi(0), -3.1f), new Vector3(1.07f, Hi(0), -3.1f), new Vector3(0.88f, 0, -3.1f),
                new Vector3(-0.88f, 0, -3.1f), hull, true);
            b.QuadFace(new Vector3(-0.88f, 0, -3.1f), new Vector3(0.88f, 0, -3.1f), new Vector3(0.36f, -0.55f, -3.1f),
                new Vector3(-0.36f, -0.55f, -3.1f), red, true);
            if (cabin)
            {
                b.RoundBox(new Vector3(0, 1.15f, 0.55f), new Vector3(1.5f, 1.5f, 1.7f), 0.08f, white, 1);
                b.RoundBox(new Vector3(0, 1.98f, 0.5f), new Vector3(1.8f, 0.12f, 2.1f), 0.05f, hull, 1);
                b.Box(new Vector3(0, 1.45f, 1.41f), new Vector3(1.2f, 0.5f, 0.03f), C("9fd0e4"));
                foreach (float s in new[] { -1f, 1f }) b.Box(new Vector3(s * 0.76f, 1.45f, 0.6f), new Vector3(0.03f, 0.5f, 0.9f),
                    C("9fd0e4"));
                b.Cylinder(new Vector3(0, 2.0f, -0.1f), 2.0f, 0.05f, 0.03f, 6, steel);
                b.Tube(new[] { new Vector3(0, 3.9f, -0.1f), new Vector3(0, 1.2f, 2.9f) }, new[] { 0.012f, 0.012f }, 4, steel);
                b.Tube(new[] { new Vector3(0, 3.4f, -0.1f), new Vector3(0, 2.2f, -2.4f) }, new[] { 0.04f, 0.03f }, 5, steel);
            }
            else for (int i = 0; i < 3; i++) b.Box(new Vector3(0, 0.62f, -1.6f + i * 1.35f), new Vector3(1.9f, 0.07f, 0.34f),
                Mats.Shade(deck, 1.08f));
            // tyres along the side, a crate and a buoy on deck
            for (int i = 0; i < 3; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    b.Push(new Vector3(s * 1.27f, 0.42f, -1.7f + i * 1.3f), Quaternion.Euler(0, 0, 90));
                    b.Torus(Vector3.zero, 0.2f, 0.075f, 12, 6, C("2a2e34"));
                    b.Pop();
                }
            b.Box(new Vector3(-0.35f, 0.62f, -2.0f), new Vector3(0.7f, 0.4f, 0.5f), C("5a9ad0"));
            b.Sphere(new Vector3(0.5f, 0.66f, -2.2f), 0.24f, C("ff8a3a"), 8, 10);
            b.Pop();
            return b;
        }

        static readonly string[] BoatC = { "2f7fb0", "3a8a5a", "e8a030", "c84a3c", "5a4a9a", "2aa0a0", "e86a4a" };

        static void Moor(Transform root, MB boat, Vector3 at, float yaw, float len, System.Random r)
        {
            var go = EnvArt.Obj("Boat", boat, root, at, yaw, false);
            var bob = go.AddComponent<Bob>();
            bob.phase = (float)r.NextDouble() * 6f;
            Moves.Mark(go.transform);
        }

        // ------------------------------------------------------------------ the harbour
        static void Harbour(Transform root, System.Random rng)
        {
            float Rf() => (float)rng.NextDouble();
            var mb = new MB { keepFlush = true };
            Color32 conc = C("bdb8ae"), edge = C("d8d2c4"), stone = C("8f8a80"), wood = C("a07a52"), dark = C("6a5038"),
                steel = C("4a5560");
            float y = HHarbour, z0 = -161.2f, z1 = QuayRect.yMax;
            Rect q = QuayRect;
            // the quay: slabs on top, blocks of stone down into the water
            for (float x = q.xMin; x < q.xMax - 0.1f; x += 4f)
                for (float z = z0; z < z1 - 0.1f; z += 4f)
                {
                    float w = Mathf.Min(4f, q.xMax - x), d = Mathf.Min(4f, z1 - z);
                    mb.Box(new Vector3(x + w * 0.5f, y - 0.05f, z + d * 0.5f), new Vector3(w - 0.03f, 0.13f, d - 0.03f),
                        Mats.Shade(conc, 0.93f + 0.1f * Rf()));
                }
            mb.Box(new Vector3(q.center.x, y - 0.12f, (z0 + z1) * 0.5f), new Vector3(q.width, 0.1f, z1 - z0), Mats.Shade(conc, 0.7f));
            mb.Box(new Vector3(q.center.x, y + 0.06f, z0 + 0.2f), new Vector3(q.width + 0.3f, 0.3f, 0.6f), edge);
            for (int row = 0; row < 7; row++)
            {
                float yy = y - 0.6f - row * 0.95f;
                for (float x = q.xMin - (row % 2) * 1.2f; x < q.xMax; x += 2.4f)
                {
                    float a = Mathf.Max(q.xMin, x), b = Mathf.Min(q.xMax, x + 2.36f);
                    if (b - a > 0.1f) mb.Box(new Vector3((a + b) * 0.5f, yy, z0 + 0.35f), new Vector3(b - a, 0.91f, 0.8f),
                        Mats.Shade(stone, (row > 1 ? 0.62f : 0.86f) + 0.2f * Rf()));
                }
                foreach (float x in new[] { q.xMin, q.xMax })
                    for (float z = z0 + 0.8f; z < z0 + 14f; z += 2.4f)
                        mb.Box(new Vector3(x, yy, z + 1.2f), new Vector3(0.8f, 0.91f, 2.36f),
                            Mats.Shade(stone, (row > 1 ? 0.62f : 0.86f) + 0.2f * Rf()));
            }
            var col = new GameObject("Quay");
            col.transform.SetParent(root, false);
            var bc = col.AddComponent<BoxCollider>();
            bc.center = new Vector3(q.center.x, y - 0.5f + 0.015f, (z0 + z1) * 0.5f);
            bc.size = new Vector3(q.width, 1f, z1 - z0);
            col.AddComponent<GroundMark>();
            // bollards and tyres along the edge
            for (float x = q.xMin + 4f; x < q.xMax; x += 8f)
            {
                bool pier = false;
                foreach (float px in PierX) pier |= Mathf.Abs(px - x) < 2.4f;
                if (pier) continue;
                mb.Cylinder(new Vector3(x, y, z0 + 1.1f), 0.5f, 0.2f, 0.17f, 10, steel);
                mb.Cylinder(new Vector3(x, y + 0.5f, z0 + 1.1f), 0.12f, 0.3f, 0.26f, 10, steel);
                mb.Push(new Vector3(x + 2f, y - 0.75f, z0 - 0.16f), Quaternion.Euler(90, 0, 0));
                mb.Torus(Vector3.zero, 0.38f, 0.14f, 14, 6, C("2a2e34"));
                mb.Pop();
            }
            // the piers, boats on both sides of them
            const float W = 1.7f;
            foreach (float px in PierX)
            {
                for (float z = z0; z > PierZ; z -= 0.34f)
                    mb.Box(new Vector3(px, y - 0.02f, z - 0.17f), new Vector3(W * 2f, 0.09f, 0.31f),
                        Mats.Shade(wood, 0.88f + 0.18f * Rf()));
                foreach (float s in new[] { -1f, 1f })
                {
                    mb.Box(new Vector3(px + s * (W - 0.2f), y - 0.17f, (z0 + PierZ) * 0.5f), new Vector3(0.2f, 0.22f, z0 - PierZ), dark);
                    for (float z = z0 - 3f; z >= PierZ; z -= 4.6f)
                        mb.Cylinder(new Vector3(px + s * (W + 0.05f), -11f, z), 11.75f + y, 0.17f, 0.15f, 8,
                            Mats.Shade(dark, 0.9f + 0.2f * Rf()));
                }
                var deck = new GameObject("Pier");
                deck.transform.SetParent(root, false);
                var dc = deck.AddComponent<BoxCollider>();
                dc.center = new Vector3(px, y - 0.2f + 0.025f, (z0 + PierZ) * 0.5f);
                dc.size = new Vector3(W * 2f + 0.3f, 0.4f, z0 - PierZ + 0.4f);
                deck.AddComponent<GroundMark>();
                var lamp = new Vector3(px + W - 0.35f, y, PierZ + 0.6f);
                mb.Cylinder(lamp, 2.6f, 0.06f, 0.05f, 8, steel);
                mb.RoundBox(lamp + Vector3.up * 2.75f, new Vector3(0.3f, 0.34f, 0.3f), 0.05f, Mats.NightGlow(C("ffe2a0")), 1);
                foreach (float s in new[] { -1f, 1f })
                {
                    if (Rf() < 0.2f) continue;
                    float size = 1.05f + 0.35f * Rf(), z = -170f - 14f * Rf();
                    Moor(root, Boat(rng, C(BoatC[rng.Next(BoatC.Length)]), size, Rf() < 0.75f),
                        new Vector3(px + s * (W + 1.9f * size), SeaY + 0.08f, z),
                        Rf() < 0.5f ? 0 : 180, 6.4f * size, rng);
                }
            }
            // nobody falls in: along the quay and round every pier
            var line = new List<Vector3> { new Vector3(-70f, y, -182f), new Vector3(q.xMin, y, z0 + 0.1f) };
            foreach (float px in PierX)
                line.AddRange(new[] { new Vector3(px - W, y, z0 + 0.1f), new Vector3(px - W, y, PierZ), new Vector3(px + W, y, PierZ),
                    new Vector3(px + W, y, z0 + 0.1f) });
            line.Add(new Vector3(q.xMax, y, z0 + 0.1f));
            line.Add(new Vector3(172f, y, -170f));
            Barrier(root, 3f, line.ToArray());

            // two sheds, a stall for the catch, containers under a crane
            void Shed(float x, float w, float d, string wall, string roof, string name)
            {
                var c = new Vector3(x, y, z1 - 2.2f - d * 0.5f);
                Color32 a = C(wall), b = C(roof);
                mb.Box(c + Vector3.up * 2.1f, new Vector3(w, 4.2f, d), a);
                for (float u = -w * 0.5f + 0.4f; u < w * 0.5f; u += 0.8f)
                    foreach (float s in new[] { -1f, 1f }) mb.Box(c + new Vector3(u, 2.1f, s * d * 0.5f), new Vector3(0.1f, 4.2f, 0.08f),
                        Mats.Shade(a, 0.86f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 e0 = c + new Vector3(-w * 0.5f - 0.4f, 4.1f, s * (d * 0.5f + 0.5f)), e1 = e0 + Vector3.right * (w + 0.8f),
                        r0 = c + new Vector3(-w * 0.5f - 0.4f, 6.1f, 0), r1 = r0 + Vector3.right * (w + 0.8f);
                    mb.QuadFace(e0, r0, r1, e1, b, true);
                    mb.QuadFace(e0 + Vector3.up * 0.12f, r0 + Vector3.up * 0.12f, r1 + Vector3.up * 0.12f, e1 + Vector3.up * 0.12f, b,
                        true);
                    Vector3 g = c + new Vector3(s * w * 0.5f, 4.2f, 0);
                    int k = mb.Vert(g + Vector3.back * d * 0.5f, Vector3.right * s, Vector2.zero, a),
                        l = mb.Vert(g + Vector3.forward * d * 0.5f, Vector3.right * s, Vector2.zero, a),
                        t = mb.Vert(g + Vector3.up * 1.95f, Vector3.right * s, Vector2.zero, a);
                    mb.Tri(k, t, l);
                    mb.Tri(k, l, t);
                }
                // the gate to the water
                mb.Box(c + new Vector3(0, 1.6f, -d * 0.5f - 0.05f), new Vector3(4f, 3.2f, 0.12f), Mats.Shade(b, 0.8f));
                for (float v = 0.4f; v < 3.2f; v += 0.4f) mb.Box(c + new Vector3(0, v, -d * 0.5f - 0.12f), new Vector3(4f, 0.05f, 0.03f),
                    Mats.Shade(b, 0.62f));
                SignBoard(root, name, c + new Vector3(0, 3.75f, -d * 0.5f - 0.2f), 180,
                    new Vector2(Mathf.Min(w - 1f, name.Length * 0.4f + 1f), 0.8f), C("2a3a4a"), b, H("fff4dc"), 0.42f);
                Solid(c + Vector3.up * 2.5f, new Vector3(w, 5f, d));
            }
            Shed(-44f, 18f, 9f, "c8d4d8", "3a7a9a", "NETS & CO");
            Shed(-20f, 16f, 9f, "e8dcc4", "b8543c", "COLD STORE");
            Color32[] boxes = { C("c84a3c"), C("2f7fb0"), C("3a8a5a"), C("e8a030"), C("d8d4cc"), C("5a4a9a") };
            void Container(Vector3 p, float yaw, Color32 c)
            {
                mb.Push(p, Quaternion.Euler(0, yaw, 0));
                mb.Box(new Vector3(0, 1.25f, 0), new Vector3(2.3f, 2.4f, 5.9f), c);
                for (float z = -2.7f; z < 2.8f; z += 0.45f)
                    foreach (float s in new[] { -1f, 1f }) mb.Box(new Vector3(s * 1.16f, 1.25f, z), new Vector3(0.06f, 2.2f, 0.18f),
                        Mats.Shade(c, 0.85f));
                foreach (float s in new[] { -0.55f, 0.55f }) mb.Box(new Vector3(s, 1.25f, 2.97f), new Vector3(0.06f, 2.2f, 0.06f),
                    Mats.Shade(c, 0.6f));
                mb.Pop();
            }
            for (int i = 0; i < 7; i++)
            {
                float x = 100f + i * 2.9f;
                int high = 1 + rng.Next(3);
                for (int k = 0; k < high; k++) Container(new Vector3(x, y + k * 2.45f, z1 - 5.2f), k == 0 ? 0 : (Rf() - 0.5f) * 3f,
                    boxes[rng.Next(boxes.Length)]);
                Solid(new Vector3(x, y + high * 1.22f, z1 - 5.2f), new Vector3(2.4f, high * 2.45f, 5.9f));
            }
            // the crane: a gantry with a cabin and a hook
            Color32 yel = C("f2b83a");
            var cr = new Vector3(132f, y, -153f);
            foreach (float sx in new[] { -4f, 4f }) foreach (float sz in new[] { -4f, 4f })
                {
                    mb.Box(cr + new Vector3(sx, 5f, sz), new Vector3(0.55f, 10f, 0.55f), yel);
                    mb.Box(cr + new Vector3(sx, 0.25f, sz), new Vector3(1.2f, 0.5f, 1.6f), steel);
                    Solid(cr + new Vector3(sx, 2f, sz), new Vector3(0.9f, 4f, 1.2f));
                }
            foreach (float sz in new[] { -4f, 4f }) mb.Box(cr + new Vector3(0, 9.8f, sz), new Vector3(8.6f, 0.6f, 0.6f), yel);
            foreach (float sx in new[] { -4f, 4f }) mb.Box(cr + new Vector3(sx, 9.8f, -4f), new Vector3(0.7f, 0.8f, 26f), yel);
            for (float z = -16f; z < 8.5f; z += 2f) mb.Box(cr + new Vector3(0, 10.1f, z), new Vector3(8f, 0.14f, 0.2f),
                Mats.Shade(yel, 0.85f));
            mb.RoundBox(cr + new Vector3(0, 11.2f, -1f), new Vector3(3f, 2f, 3.4f), 0.15f, C("f4f0e8"), 1);
            mb.Box(cr + new Vector3(0, 11.3f, -2.72f), new Vector3(2.4f, 1f, 0.05f), C("9fd0e4"));
            foreach (float s in new[] { -0.4f, 0.4f }) mb.Box(cr + new Vector3(s, 7.2f, -11f), new Vector3(0.04f, 5.2f, 0.04f), steel);
            Container(cr + new Vector3(0, 2.1f, -11f), 90, boxes[3]);

            // the fish market
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(12f + i * 6f, y, z1 - 6.5f);
                Color32 awn = C(new[] { "e84a4a", "3a8ae0", "ffb030", "3aa86a" }[i]);
                mb.Box(p + new Vector3(0, 0.45f, 0), new Vector3(3.4f, 0.9f, 1.3f), Mats.Shade(wood, 1.05f));
                mb.Box(p + new Vector3(0, 0.95f, 0), new Vector3(3.5f, 0.1f, 1.4f), C("dfe8ec"));
                for (int k = 0; k < 9; k++)
                    mb.Sphere(p + new Vector3(-1.45f + k * 0.36f, 1.06f, (Rf() - 0.5f) * 0.7f), new Vector3(0.09f, 0.07f, 0.24f),
                        C(new[] { "ff8a5a", "9ab0c0", "f0c040", "e86a6a" }[(k + i) % 4]), 6, 8);
                foreach (float sx in new[] { -1.7f, 1.7f }) foreach (float sz in new[] { -0.8f, 0.8f }) mb.Box(p
                    + new Vector3(sx, 1.25f, sz), new Vector3(0.07f, 2.5f, 0.07f), C("f0ece4"));
                for (int k = 0; k < 8; k++)
                    mb.QuadFace(p + new Vector3(-1.8f + k * 0.45f, 2.35f, -1.25f), p + new Vector3(-1.8f + k * 0.45f, 2.75f, 0.9f), p
                        + new Vector3(-1.35f + k * 0.45f, 2.75f, 0.9f), p + new Vector3(-1.35f + k * 0.45f, 2.35f, -1.25f),
                        k % 2 == 0 ? awn : C("fbf8f2"), true);
                Solid(p + Vector3.up * 0.6f, new Vector3(3.6f, 1.2f, 1.6f));
            }
            for (int i = 0; i < 26; i++)
            {
                float x = q.xMin + 6f + Rf() * (q.width - 12f), z = z0 + 3.5f + Rf() * 6f, s = 0.6f + 0.4f * Rf();
                if (Mathf.Abs(x - cr.x) < 7f) continue;
                bool pier = false;
                foreach (float px in PierX) pier |= Mathf.Abs(px - x) < 3f;
                if (pier) continue;
                var p = new Vector3(x, y, z);
                if (i % 3 == 0) Put(EnvArt.Barrel(boxes[rng.Next(boxes.Length)]), p, Rf() * 90f);
                else Put(EnvArt.Crate(Vector3.one * s, C(i % 3 == 1 ? "b08850" : "5a9ad0")), p, Rf() * 40f);
                Solid(p + Vector3.up * 0.4f, new Vector3(s, 0.9f, s));
            }
            foreach (var c in mb.Cells(60f)) EnvArt.Obj("Harbour", c, root, Vector3.zero, 0, false);
        }

        // ------------------------------------------------------------------ the beach at Coral Cove
        static void Cove(Transform root, System.Random rng)
        {
            float Rf() => (float)rng.NextDouble();
            var mb = new MB { keepFlush = true };
            Color32 wood = C("a07a52"), dark = C("6a5038"), rope = C("d8c8a0");
            // two jetties
            foreach (float jx in new[] { -364f, -324f })
            {
                const float Z0 = -361f, Z1 = -396f, Y = SeaY + 0.95f, W = 1.2f;
                for (float z = Z0; z > Z1; z -= 0.34f) mb.Box(new Vector3(jx, Y - 0.05f, z - 0.17f), new Vector3(W * 2f, 0.09f, 0.31f),
                    Mats.Shade(wood, 0.88f + 0.18f * Rf()));
                foreach (float s in new[] { -1f, 1f })
                    for (float z = Z0 - 2f; z >= Z1; z -= 4f) mb.Cylinder(new Vector3(jx + s * (W + 0.05f), -9f, z), 9.7f + Y, 0.14f, 0.12f,
                        7, Mats.Shade(dark, 0.9f + 0.2f * Rf()));
                var d = new GameObject("Jetty");
                d.transform.SetParent(root, false);
                var dc = d.AddComponent<BoxCollider>();
                dc.center = new Vector3(jx, Y - 0.2f, (Z0 + Z1) * 0.5f);
                dc.size = new Vector3(W * 2f, 0.4f, Z0 - Z1 + 0.6f);
                d.AddComponent<GroundMark>();
                foreach (float s in new[] { -1f, 1f })
                    Moor(root, Boat(rng, C(BoatC[rng.Next(BoatC.Length)]), 0.85f + 0.2f * Rf(), s > 0),
                        new Vector3(jx + s * 3.0f, SeaY + 0.06f, -388f - 3f * Rf()), 180, 6f, rng);
            }
            // parasols and towels, palms along the road, a few rocks where the water begins
            string[] gay = { "ff6a5a", "ffd040", "3aa8e0", "ff8ac0", "5ac88a" };
            for (float x = -388f; x < -96f; x += 7.5f + Rf() * 6f)
            {
                if (x > StationRect.xMin - 6f && x < StationRect.xMax + 6f || Mathf.Abs(x + 364f) < 5f
                    || Mathf.Abs(x + 324f) < 5f) continue;
                // the dry sand lies between the road and four metres from the water
                float z = -362f;
                while (z > -376f && ShoreDist(x, z - 0.5f) > 4.5f) z -= 0.5f;
                z = Mathf.Lerp(-361.5f, z, 0.5f + 0.5f * Rf());
                var p = G3(x, z);
                Color32 a = C(gay[rng.Next(gay.Length)]);
                mb.Cylinder(p, 2.2f, 0.035f, 0.035f, 6, C("f4f0e8"));
                const int S = 10;
                for (int i = 0; i < S; i++)
                {
                    Vector3 R(float k) => p + new Vector3(Mathf.Sin(k * 6.2832f / S) * 1.5f, 1.85f, Mathf.Cos(k * 6.2832f / S) * 1.5f);
                    int t = mb.Vert(p + Vector3.up * 2.35f, Vector3.up, Vector2.zero, i % 2 == 0 ? a : C("fbf8f2")),
                        u = mb.Vert(R(i), Vector3.up, Vector2.zero, i % 2 == 0 ? a : C("fbf8f2")),
                        v = mb.Vert(R(i + 1), Vector3.up, Vector2.zero, i % 2 == 0 ? a : C("fbf8f2"));
                    mb.Tri(t, u, v);
                    mb.Tri(t, v, u);
                }
                foreach (float s in new[] { -0.9f, 0.9f })
                {
                    var q = G3(p + new Vector3(s, 0, -0.6f), 0.03f);
                    mb.Push(q, Lay(q.x, q.z, 180f + (Rf() - 0.5f) * 20f, 0.8f, 0.4f));
                    mb.Box(Vector3.zero, new Vector3(0.75f, 0.03f, 1.8f), C(gay[rng.Next(gay.Length)]));
                    mb.Box(new Vector3(0, 0.02f, 0), new Vector3(0.3f, 0.03f, 1.8f), C("fbf8f2"));
                    mb.Pop();
                }
                Solid(p + Vector3.up, new Vector3(0.12f, 2f, 0.12f));
                taken.Add(Around(p.x, p.z, 1.6f));
            }
            for (float x = -396f; x < -76f; x += 9f + Rf() * 5f)
            {
                if (!Clear(new Vector3(x, 0, CoastZ - 5f)) || x > StationRect.xMin - 3f && x < StationRect.xMax + 3f) continue;
                var p = G3(x, CoastZ - 7.2f - Rf() * 1.2f, -0.1f);
                var t = NatureArt.Tree(NatureArt.Kind.Palm, rng, false, 0.95f + 0.25f * Rf()) ?? Tree(rng);
                if (!Free(Around(p.x, p.z, 0.6f))) continue;
                Put(t, p, Rf() * 360f);
                Solid(p + Vector3.up, new Vector3(0.4f, 2f, 0.4f));
                taken.Add(Around(p.x, p.z, 0.8f));
            }
            for (int i = 0; i < 150; i++)
            {
                float x = -440f + Rf() * 900f, z = 0;
                if (x > -262f && x < -204f || x > -70f && x < 170f) continue;
                for (float t = -100f; t > -400f; t -= 1.5f) if (ShoreDist(x, t) < Rf() * 2f - 1.5f) { z = t; break; }
                if (z == 0) continue;
                var p = new Vector3(x, LandH(x, z), z);
                mb.Push(p, Quaternion.Euler(0, Rf() * 360f, 0));
                Boulder(mb, 0.4f + Rf() * 0.9f, rng);
                mb.Pop();
            }
            foreach (var c in mb.Cells(60f)) EnvArt.Obj("Cove", c, root, Vector3.zero, 0, false);
        }
    }

    /// <summary>A boat at its mooring: it rises and falls and rolls a little.</summary>
    public class Bob : MonoBehaviour
    {
        public float phase;
        Vector3 at;
        Quaternion turn;

        void Start()
        {
            at = transform.localPosition;
            turn = transform.localRotation;
        }

        void Update()
        {
            float t = Time.time + phase;
            transform.localPosition = at + Vector3.up * (Mathf.Sin(t * 0.9f) * 0.07f);
            transform.localRotation = turn * Quaternion.Euler(Mathf.Sin(t * 0.7f) * 1.2f, 0, Mathf.Sin(t * 1.1f + 1f) * 2.2f);
        }
    }
}

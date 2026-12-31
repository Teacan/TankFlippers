using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The mountain from outside: the rock face with the gate, two windows and two waterfalls, a terrace by the sea before
    /// it.</summary>
    public sealed partial class SeaCave
    {
        /// <summary>Builds it in a frame of its own (the gate is at z = 2 .. 5 there) and hands back the rock people can bump
        /// into.</summary>
        List<Cavern.Piece> Outside()
        {
            var r = new System.Random(31);
            const float Pane0 = 5.2f;
            float High(float x, float z)
            {
                float a = 50f * Mathf.Exp(-Mathf.Pow((x - 6f) / 25f, 2f) - Mathf.Pow((z - 36f) / 26f, 2f)),
                    b = 30f * Mathf.Exp(-Mathf.Pow((x + 27f) / 17f, 2f) - Mathf.Pow((z - 27f) / 19f, 2f)),
                    c = 25f * Mathf.Exp(-Mathf.Pow((x - 38f) / 14f, 2f) - Mathf.Pow((z - 26f) / 17f, 2f)),
                    d = 13f * Mathf.Exp(-Mathf.Pow((x - 2f) / 34f, 2f) - Mathf.Pow((z - 12f) / 15f, 2f));
                float h = Mathf.Max(a, Mathf.Max(b, c)) * 0.75f + (a + b + c) * 0.25f + d - 2.4f;
                // (a shoulder on both sides, high enough for the rooms behind it)
                h = Mathf.Max(h, 15f * Smooth(-3f, 6f, z));
                return h + (Cavern.Noise(new Vector3(x, 0, z) * 0.11f, 4) - 0.5f) * 9f;
            }
            float Face(float x, float y) => 3.4f + 0.2f * y + 0.003f * x * x + (Cavern.Noise(new Vector3(x * 0.16f, y * 0.12f, 0), 6)
                - 0.5f) * 4.5f;
            float Open(Vector3 p) => Mathf.Min(Blob(p.x - 13.8f, p.y - 7.4f, 1.6f, (-2.6f, -0.3f, 2.5f), (0.6f, 0.5f, 3.0f),
                (3.4f, -0.4f, 2.3f)),
                Blob(p.x + 13.2f, p.y - 5.6f, 1.0f, (-0.9f, 0f, 1.7f), (1.1f, 0.3f, 1.6f)));
            Vector3 boxA = new Vector3(13.8f, 7.4f, 10.5f), halfA = new Vector3(6.6f, 4.2f, 4.8f), boxB = new Vector3(-13.2f, 5.6f, 9.5f),
                halfB = new Vector3(3.8f, 2.8f, 3.8f);
            bool Tank(Vector3 p) => p.z > Pane0 + 0.5f && p.y < 12.5f && (Cavern.Box(p, boxA, halfA, 1.5f) < 0.9f && Open(p) < 1.6f
                || Cavern.Box(p, boxB, halfB, 1.2f) < 0.9f && Open(p) < 1.2f);
            float end = Threshold - FrontAt.z; // (from here on the way in belongs to the rock of the cave)
            var cliff = new Cavern { seed = 17, bulge = 1.5f, bulgeSize = 3.6f, grain = 0.35f, grainSize = 1.1f, flat = 0.72f };
            cliff.shape = p =>
            {
                float f = Mathf.Min((High(p.x, p.z) - p.y) * 0.62f, (p.z - Face(p.x, p.y)) * 0.95f);
                // a front of rock round the gate and the windows, set forward
                f = Cavern.Fill(f, Mathf.Max(Portal(p) - 1.7f, Mathf.Abs(p.z - 3.4f) - 3.0f), 1.2f);
                f = Cavern.Fill(f, Mathf.Max(Open(p) - 1.0f, Mathf.Abs(p.z - Pane0 - 0.4f) - 1.6f), 1.2f);
                f = Cavern.Join(f, Cavern.Box(p, boxA, halfA, 1.5f), 0.5f);
                f = Cavern.Join(f, Cavern.Box(p, boxB, halfB, 1.2f), 0.5f);
                return Mathf.Max(f, -p.y - 0.4f);
            };
            cliff.late = (p, f) =>
            {
                if (p.z > 24f || p.y > 14f) return f;
                f = Cavern.Join(f, Mathf.Max(Open(p), Mathf.Abs(p.z - Pane0) - 4.6f), 0.5f);
                return Cavern.Join(f, Mathf.Max(Portal(p), Mathf.Abs(p.z - 8f) - 14f), 0.4f);
            };
            cliff.busy = (p, far) => p.z < 12f + far && p.y < 13f + far && Mathf.Abs(p.x) < 22f + far;
            cliff.rough = p => p.z > Pane0 - 0.6f && p.z < Pane0 + 0.5f && Open(p) < 0.4f ? 0.2f : Portal(p) < 0.4f && p.z < 22f
                ? p.y < 0.5f ? 0f : 0.35f : p.y < 0.6f ? 0.5f : 1f;
            cliff.kind = p => p.z > end && Portal(p) < 1.3f ? -1 : Tank(p) ? 1 : 0;
            Color wetA = Mats.Hex("55738f"), wetB = Mats.Hex("86a2b8"), wetLow = Mats.Hex("587690"), dryA = Mats.Hex("7c756c"),
                dryB = Mats.Hex("b0a088"),
                green = Mats.Hex("4c8a34"), light = Mats.Hex("6ea444");
            cliff.paint = (p, n, open, rnd) =>
            {
                if (Tank(p)) return Strata(p, n, open, rnd, wetA, wetB, wetLow, 0f);
                float t = Cavern.Noise(new Vector3(p.x * 0.05f, p.y * 0.42f + Cavern.Noise(p * 0.12f, 5) * 2.2f, p.z * 0.05f), 3);
                var c = Color.Lerp(dryA, dryB, Mathf.SmoothStep(0.25f, 0.75f, t));
                float g = Mathf.Clamp01((n.y - 0.42f) * 3.5f) * Mathf.Clamp01(1.6f - p.y / 46f);
                c = Color.Lerp(c, Color.Lerp(green, light, Cavern.Noise(p * 0.2f, 8)), g);
                return Mats.Shade((Color32)c, Mathf.Lerp(0.6f, 1.06f, open) * (0.95f + 0.1f * rnd));
            };
            var n = front = new Nook(root, cliff, "Front", FrontAt);
            var rock = cliff.Build(n.t, "Cliff", new Vector3(-58f, -1f, -4f), new Vector3(64f, 60f, 74f), 0.55f, 15, true,
                Mats.Toon(Color.white, null, false, 0.05f, 0f, "cliff"), RockMat(1.25f));
            Tris += cliff.Tris;
            var walls = new List<Cavern.Piece>();
            foreach (var p in rock)
            {
                placed.Add(p.go);
                if (p.kind == 1) p.go.layer = Layers.Wet;
                p.box.center += FrontAt;
                life.Still(p.go, p.box, p.box.center.z > 9f ? CaveLife.Peak : CaveLife.Front);
                if (p.kind == 0 && p.box.min.y < 3f && p.box.min.z < Threshold + 1f) walls.Add(p);
            }

            // the terrace, the lawn, the sea all round
            var land = new MB { keepFlush = true };
            land.Box(new Vector3(-6f, -0.55f, 9f), new Vector3(110f, 1f, 96f), Cc("7cb24c"));
            Put(n, "Lawn", land);
            var pave = new MB { keepFlush = true };
            for (float x = -15f; x < 15f; x += 1.5f)
                for (float z = -33f; z < 2f; z += 1.5f)
                {
                    float w = 5f + 9.5f * Mathf.Clamp01(1f - Mathf.Abs(z + 9f) / 12f);
                    if (Mathf.Abs(x + 0.75f) > w) continue;
                    pave.RoundBox(new Vector3(x + 0.75f, 0f, z + 0.75f), new Vector3(1.46f, 0.12f, 1.46f), 0.03f,
                        Color32.Lerp(Cc("d2c6ae"), Cc("e6dcc6"), (float)r.NextDouble()), 1);
                }
            Put(n, "Paving", pave);
            var sea = new MB { keepFlush = true };
            sea.QuadFace(new Vector3(-700f, -0.7f, -700f), new Vector3(-700f, -0.7f, 700f), new Vector3(700f, -0.7f, 700f),
                new Vector3(700f, -0.7f, -700f), Cc("2f9ccc"), true);
            Put(n, "Sea", sea, default, 0, null, false);
            var shore = new MB { keepFlush = true };
            foreach (var (c, s) in new[] { (new Vector3(-6f, -0.66f, -41.5f), new Vector3(122f, 0.5f, 6f)),
                (new Vector3(51.5f, -0.66f, 9f), new Vector3(6f, 0.5f, 106f)),
                (new Vector3(-63.5f, -0.66f, 9f), new Vector3(6f, 0.5f, 106f)) }) shore.Box(c, s, Cc("ecdcae"));
            Put(n, "Shore", shore);
            // a balustrade: this far and no further
            Vector3[] edge = { new Vector3(-17f, 0, 4.5f), new Vector3(-17f, 0, -22f), new Vector3(-8.5f, 0, -34.5f),
                new Vector3(8.5f, 0, -34.5f), new Vector3(17f, 0, -22f), new Vector3(17f, 0, 4.5f) };
            var wall = new MB { keepFlush = true };
            for (int i = 1; i < edge.Length; i++)
            {
                Vector3 a = edge[i - 1], d = edge[i] - a;
                var q = Quaternion.LookRotation(d);
                int k = Mathf.RoundToInt(d.magnitude / 0.62f);
                foreach (var (y, h, wide) in new[] { (0.14f, 0.28f, 0.42f), (0.98f, 0.16f, 0.44f) })
                {
                    wall.Push(a + d * 0.5f + Vector3.up * y, q);
                    wall.RoundBox(Vector3.zero, new Vector3(wide, h, d.magnitude + 0.3f), 0.05f, Cc("d8ccb4"), 1);
                    wall.Pop();
                }
                for (int m = 0; m <= k; m++) wall.Cylinder(a + d * (m / (float)k) + Vector3.up * 0.25f, 0.68f, m == 0 || m == k ? 0.24f
                    : 0.1f, m == 0 || m == k ? 0.24f : 0.08f, 8, Cc("e2d8c4"));
            }
            Put(n, "Balustrade", wall);
            Fence(n, false, edge);

            // light and life behind the glass
            var haze = Haze(new Color(0.1f, 0.6f, 0.85f, 0.12f), new Color(0.03f, 0.36f, 0.66f, 0.92f), 0.13f);
            Pane(n, new Vector3(13.9f, 7.4f, Pane0), new Vector2(13f, 8.4f), haze, Open);
            Pane(n, new Vector3(-13.1f, 5.6f, Pane0), new Vector2(7.6f, 5.4f), haze, Open);
            Beast(n, ParkView.Shark(5.0f, 0), 5.0f, 0.42f, 0.7f, 0f, new Vector3(13.8f, 7.9f, 9.6f), 3.6f, 1.9f, 0.4f, 1f, 1.2f, 8f);
            Beast(n, ParkView.Manta(3.4f), 3.4f, 0.05f, 0.5f, 0.03f, new Vector3(13.8f, 6.4f, 9.2f), 3.4f, 1.6f, 0.5f, 4f, 0.9f, 18f);
            Shoal(n, "Yellow Tang", 16, 0.6f, new Vector3(-13.2f, 5.6f, 8.2f), 2.0f, 1.0f, new Vector3(1.6f, 0.9f, 1.0f), 0.7f, r);
            var blue = new Color(0.6f, 0.9f, 1f);
            Lamp(n, new Vector3(12f, 10f, 8f), blue, 12f, 13f, true);
            Lamp(n, new Vector3(16.6f, 9f, 8f), blue, 12f, 11f, true);
            Lamp(n, new Vector3(-13.2f, 7.4f, 7.6f), blue, 9f, 8f, true);

            // two waterfalls beside the gate, a basin under each
            var fall = new MB { keepFlush = true };
            foreach (float s in new[] { -1f, 1f })
            {
                float fx = s * 7.4f;
                for (int i = 0; i < 46; i++)
                {
                    float x = fx + Rn(r, -1.35f, 1.35f), w = Rn(r, 0.05f, 0.15f), top = Rn(r, 15f, 16.4f);
                    var p = new List<Vector3>();
                    var q = new List<float>();
                    float z = 9f;
                    if (n.Hit(new Vector3(x, top, -4f), Vector3.forward, 20f, out var h, out _)) z = h.z;
                    float foot = -0.9f + Rn(r, -0.35f, 0.35f), sway = Rn(r, 0f, 6.28f), out0 = z - 0.15f;
                    p.Add(new Vector3(x, top + 0.35f, z + 1f));
                    q.Add(w * 0.8f);
                    for (int k = 0; k <= 12; k++)
                    {
                        float t = k / 12f;
                        p.Add(new Vector3(x + Mathf.Sin(sway + t * 7f) * 0.07f, Mathf.Lerp(top, 0.1f, t * t),
                            Mathf.Lerp(out0, foot, 1f - (1f - t) * (1f - t))));
                        q.Add(w * Mathf.Lerp(0.95f, 1.35f, t) * (0.85f + 0.3f * Mathf.PerlinNoise(t * 5f, i * 1.7f)));
                    }
                    fall.Tube(p, q, 6, i % 3 == 0 ? Cc("f2fbff") : i % 3 == 1 ? Cc("c4e8f6") : Cc("8ccfea"));
                }
                for (int i = 0; i < 22; i++)
                    fall.Sphere(new Vector3(fx + Rn(r, -1.9f, 1.9f), Rn(r, 0.15f, 0.6f), -1.0f + Rn(r, -0.8f, 0.8f)), Rn(r, 0.12f, 0.32f),
                        Cc("e4f4fa"), 6, 8);
                fall.Disc(new Vector3(fx, 0.26f, -1.6f), 3.0f, 28, Vector3.up, Cc("5cc4dc"));
                for (int i = 0; i < 22; i++)
                {
                    float a = i * Mathf.PI * 2f / 22f;
                    fall.Push(new Vector3(fx + Mathf.Cos(a) * 3.1f, 0.12f, -1.6f + Mathf.Sin(a) * 3.1f),
                        Quaternion.Euler(0, Rn(r, 0, 360f), 0));
                    PropArt.Rock(fall, new Vector3(0, -0.15f, 0), new Vector3(Rn(r, 0.8f, 1.2f), Rn(r, 0.55f, 0.85f), Rn(r, 0.7f, 1.0f)),
                        Cc("a89c8c"), Cc("8a8278"), r, 0.12f);
                    fall.Pop();
                }
                Fence(n, true, Ring(new Vector3(fx, 0, -1.6f), 3.5f, 14));
                life.Sound(Sfx.Source(10, n.t, new Vector3(fx, 2f, -1.6f), 4f, 26f), 0.4f);
            }
            Put(n, "Falls", fall);

            // the sign over the gate
            var sign = new MB();
            sign.RoundBox(Vector3.zero, new Vector3(10.6f, 2.3f, 0.34f), 0.14f, Cc("6b4a30"), 2);
            sign.RoundBox(new Vector3(0, 0, -0.1f), new Vector3(10.1f, 1.8f, 0.3f), 0.1f, Cc("123a56"), 2);
            foreach (float s in new[] { -1f, 1f }) sign.Tube(new[] { new Vector3(s * 4.2f, 1.1f, 0), new Vector3(s * 3.9f, 2.6f, 0.9f) },
                new[] { 0.09f, 0.09f }, 8, Cc("d8c49a"));
            var sg = Put(n, "Sign", sign, new Vector3(0, 9.0f, -0.6f));
            Locations.Label(sg.transform, "SEA LIFE BAY", new Vector3(0, 0.02f, -0.29f), 180f, 1.42f, Mats.Hex("e8fbff"));

            // green, and people
            MB trees = new MB { keepFlush = true };
            for (int i = 0; i < 1100; i++)
            {
                var o = new Vector3(Rn(r, -50f, 56f), 70f, Rn(r, 6f, 46f));
                if (!n.Hit(o, Vector3.down, 80f, out var p, out var nn) || nn.y < 0.5f || p.y > 44f || p.y < 2f
                    || p.y < 16f && p.z < 16f && (Open(p) < 2.5f || Portal(p) < 4f)) continue;
                var t = NatureArt.Tree(r.NextDouble() < 0.7 ? NatureArt.Kind.Pine : NatureArt.Kind.Round, r, false, Rn(r, 0.36f, 0.6f));
                if (t != null) trees.Add(t, p - Vector3.up * 0.2f, Rn(r, 0, 360f));
            }
            foreach (var c in trees.Cells(20f))
            {
                var go = Put(n, "Trees", c);
                placed.Add(go);
                var b = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                b.center += FrontAt;
                life.Still(go, b, b.center.z > 12f ? CaveLife.Peak : CaveLife.Front);
            }
            foreach (var (x, z, k) in new[] { (-20f, -16f, 1.1f), (22f, -15f, 1.15f), (-16.5f, -27f, 1.1f), (15.5f, -28f, 1.0f),
                (-21.5f, -4f, 1.1f), (23.5f, -4f, 1.2f), (27f, -11f, 1.1f), (31f, -7f, 1.25f), (34f, -18f, 1.1f), (-26f, -12f, 1.15f),
                    (-32f, -7f, 1.2f), (-36f, -20f, 1.15f), (40f, -26f, 1.2f) })
            {
                var t = Palm(r, k);
                if (t != null) Put(n, "Palm", t, new Vector3(x, -0.05f, z), Rn(r, 0, 360f));
            }
            foreach (var p in new[] { new Vector3(-3.4f, 0.05f, -4.6f), new Vector3(3.4f, 0.05f, -4.6f), new Vector3(-5.6f, 0.05f, -17f),
                new Vector3(5.6f, 0.05f, -17f) }) Lantern(n, p, 0);
            int id = 2;
            foreach (var (x, z, yaw) in new[] { (-1.4f, -7f, 4f), (-2.4f, -7.3f, -6f), (4.6f, -7.4f, 40f), (-3.8f, -12f, 30f),
                (4.8f, -10.5f, -50f), (2.6f, -15.5f, 0f), (3.6f, -15.2f, -8f),
                (-8.6f, -9.4f, 60f), (-3.4f, -20f, 8f), (7.2f, -21f, 172f), (8.1f, -20.6f, 188f) }) Visitor(n, id++ * 3, x, z, yaw);
            Stroller(n, 80, 1.2f, 0.2f, FrontAt + new Vector3(1.6f, 0.07f, -28f), FrontAt + new Vector3(2f, 0.07f, -6f), FrontAt
                + new Vector3(1.8f, 0.07f, 6f));
            return walls;
        }

        static MB Palm(System.Random r, float size)
        {
            MB mb = null;
            for (int i = 0; i < 8; i++) // (not the stumpy one)
            {
                mb = NatureArt.Tree(NatureArt.Kind.Palm, r, false, size);
                if (mb == null) break;
                float top = 0, fat = 0;
                foreach (var v in mb.V) top = Mathf.Max(top, v.y);
                foreach (var v in mb.V) if (v.y > top * 0.2f && v.y < top * 0.35f) fat = Mathf.Max(fat, new Vector2(v.x, v.z).magnitude);
                if (top > 3.6f * size && fat < 0.2f * top) break;
            }
            return mb;
        }
    }
}

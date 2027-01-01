using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Work = System.Threading.Tasks.Task;

namespace TF
{
    /// <summary>The mountain from outside: a massif over all the rooms, the rock face with the gate, two windows and two waterfalls, and
    /// a forecourt before it, open to the street.</summary>
    public sealed partial class SeaCave
    {
        Cavern cliff;
        readonly System.Threading.Tasks.Task<List<Vector3>> woods;
        const float Pane0 = 5.2f;

        /// <summary>How high the mountain is (plan coordinates). It rises steeply from the edge of its lot, high enough for whatever is
        /// underneath, to one tall peak behind the gate and three lower ones.</summary>
        static float High(float x, float z)
        {
            float Peak(float cx, float cz, float rx, float rz, float h) =>
                h * Mathf.Exp(-(x - cx) * (x - cx) / (rx * rx) - (z - cz) * (z - cz) / (rz * rz));
            float wob = (Cavern.Noise(new Vector3(x, 0, z) * 0.07f, 12) - 0.5f) * 9f,
                edge = Mathf.Min(Mathf.Min(x + 77f, 65f - x), 109f - z) + wob;
            float a = Peak(6f, 32f, 25f, 26f, 50f), b = Peak(-27f, 24f, 17f, 19f, 30f), c = Peak(38f, 22f, 15f, 18f, 26f),
                d = Peak(2f, 6f, 34f, 15f, 13f), e = Peak(-36f, 62f, 22f, 24f, 38f), f = Peak(30f, 66f, 22f, 20f, 34f),
                h = Mathf.Max(Mathf.Max(a, b), Mathf.Max(c, Mathf.Max(e, f))) * 0.75f + (a + b + c + e + f) * 0.25f + d - 2.4f;
            // (over the rooms it is never lower than this)
            h = Mathf.Max(h, 15f * Smooth(-9f, 0f, z));
            h = Mathf.Max(h, 23f * Smooth(14f, 30f, z));
            h += (Cavern.Noise(new Vector3(x, 0, z + 6f) * 0.11f, 4) - 0.5f) * 9f;
            return Mathf.Lerp(-3f, h, Smooth(-1f, 12f, edge));
        }

        /// <summary>The rock face (front coordinates): the further to the side, the further back.</summary>
        static float Face(float x, float y) => 3.4f + 0.2f * y + 0.003f * x * x + (Cavern.Noise(new Vector3(x * 0.16f, y * 0.12f, 0), 6)
            - 0.5f) * 4.5f;

        static float Open(Vector3 p) => Mathf.Min(Blob(p.x - 13.8f, p.y - 7.4f, 1.6f, (-2.6f, -0.3f, 2.5f), (0.6f, 0.5f, 3.0f),
            (3.4f, -0.4f, 2.3f)),
            Blob(p.x + 13.2f, p.y - 5.6f, 1.0f, (-0.9f, 0f, 1.7f), (1.1f, 0.3f, 1.6f)));

        /// <summary>Is the ground hidden under the mountain here (plan coordinates)?</summary>
        public static bool Buried(float x, float z) => High(x, z) > 2.5f && z + 6f > Face(x, 0) + 2.5f && Mathf.Abs(x) > 5f;

        /// <summary>The field of the mountain, in a frame of its own (the gate is at z = 2 .. 5 there).</summary>
        void Cliff()
        {
            Vector3 boxA = new Vector3(13.8f, 7.4f, 10.5f), halfA = new Vector3(6.6f, 4.2f, 4.8f), boxB = new Vector3(-13.2f, 5.6f, 9.5f),
                halfB = new Vector3(3.8f, 2.8f, 3.8f);
            bool Tank(Vector3 p) => p.z > Pane0 + 0.5f && p.z < 17f && p.y < 12.5f && (Cavern.Box(p, boxA, halfA, 1.5f) < 0.9f
                && Open(p) < 1.6f || Cavern.Box(p, boxB, halfB, 1.2f) < 0.9f && Open(p) < 1.2f);
            float end = Threshold - FrontAt.z; // (from here on the way in belongs to the rock of the cave)
            cliff = new Cavern { seed = 17, bulge = 1.5f, bulgeSize = 3.6f, grain = 0.35f, grainSize = 1.1f, flat = 0.72f };
            cliff.shape = p =>
            {
                float f = Mathf.Min((High(p.x, p.z + FrontAt.z) - p.y) * 0.62f, (p.z - Face(p.x, p.y)) * 0.95f);
                if (p.z < 20f && Mathf.Abs(p.x) < 28f)
                {
                    // a front of rock round the gate and the windows, set forward
                    f = Cavern.Fill(f, Mathf.Max(Portal(p) - 1.7f, Mathf.Abs(p.z - 3.4f) - 3.0f), 1.2f);
                    f = Cavern.Fill(f, Mathf.Max(Open(p) - 1.0f, Mathf.Abs(p.z - Pane0 - 0.4f) - 1.6f), 1.2f);
                    f = Cavern.Join(f, Cavern.Box(p, boxA, halfA, 1.5f), 0.5f);
                    f = Cavern.Join(f, Cavern.Box(p, boxB, halfB, 1.2f), 0.5f);
                }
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
            cliff.kind = p => p.z > end && p.z < 24f && Portal(p) < 1.3f ? -1 : Tank(p) ? 1 : 0;
            Color wetA = Mats.Hex("55738f"), wetB = Mats.Hex("86a2b8"), wetLow = Mats.Hex("587690"), dryA = Mats.Hex("625c56"),
                dryB = Mats.Hex("94866f"), green = Mats.Hex("3f7a2c"), light = Mats.Hex("5c9238");
            cliff.paint = (p, n, open, rnd) =>
            {
                if (Tank(p)) return Strata(p, n, open, rnd, wetA, wetB, wetLow, 0f);
                float t = Cavern.Noise(new Vector3(p.x * 0.05f, p.y * 0.42f + Cavern.Noise(p * 0.12f, 5) * 2.2f, p.z * 0.05f), 3);
                var c = Color.Lerp(dryA, dryB, Mathf.SmoothStep(0.25f, 0.75f, t));
                float g = Mathf.Clamp01((n.y - 0.42f) * 3.5f) * Mathf.Clamp01(1.6f - p.y / 46f);
                c = Color.Lerp(c, Color.Lerp(green, light, Cavern.Noise(p * 0.2f, 8)), g);
                return Mats.Shade((Color32)c, Mathf.Lerp(0.6f, 1.06f, open) * (0.95f + 0.1f * rnd));
            };
        }

        /// <summary>Where a tree can stand on the mountain (plan coordinates; worked out beside the main thread).</summary>
        List<Vector3> Woods()
        {
            var r = new System.Random(32);
            var l = new List<Vector3>();
            for (int i = 0; i < 6000 && l.Count < 620; i++)
            {
                float x = Rn(r, -78f, 66f), z = Rn(r, -2f, 116f), top = High(x, z + FrontAt.z);
                if (top < 1.5f || top > 48f) continue;
                if (!cliff.Hit(new Vector3(x, top + 4f, z), Vector3.down, 14f, out var p, out var nn) || nn.y < 0.55f || p.y > 44f || p.y < 1.5f
                    || p.y < 16f && p.z < 16f && (Open(p) < 2.5f || Portal(p) < 4f)) continue;
                bool near = false;
                foreach (var o in l) near |= (o - p - FrontAt).sqrMagnitude < 5f;
                if (!near) l.Add(p + FrontAt);
            }
            return l;
        }

        /// <summary>The same in town space, for the town's forester.</summary>
        public List<Vector3> Trees() => woods.Result.ConvertAll(p => root.localPosition + p);

        /// <summary>What stands and runs before the mountain.</summary>
        IEnumerator Outside()
        {
            var r = new System.Random(31);
            var n = front;
            // the forecourt: old slabs from the street to the gate, a car park beside them
            var pave = new MB { keepFlush = true };
            for (float x = -15f; x < 15f; x += 1.5f)
                for (float z = -23.9f; z < 2f; z += 1.5f)
                {
                    float w = 6.5f + 8f * Mathf.Clamp01(1f - Mathf.Abs(z + 9f) / 13f);
                    if (Mathf.Abs(x + 0.75f) > w) continue;
                    pave.RoundBox(new Vector3(x + 0.75f, 0f, z + 0.75f), new Vector3(1.46f, 0.12f, 1.46f), 0.03f,
                        Color32.Lerp(Cc("d2c6ae"), Cc("e6dcc6"), (float)r.NextDouble()), 1);
                }
            Ground.Add(Put(n, "Paving", pave).GetComponent<MeshRenderer>());
            Solid(n, new Vector3(0, -0.93f, -9.8f), new Vector3(29f, 2f, 28.8f));
            var lot = new MB { keepFlush = true };
            lot.Box(new Vector3(21.5f, -0.05f, -17.2f), new Vector3(19f, 0.14f, 11f), Cc("5b6068"));
            for (int i = 0; i < 5; i++) lot.Box(new Vector3(16.4f + i * 3f, 0.025f, -14.2f), new Vector3(0.12f, 0.02f, 4.6f), Cc("eef0ea"));
            Ground.Add(Put(n, "CarPark", lot, default, 0, null, false).GetComponent<MeshRenderer>());
            yield return null;

            // light and life behind the glass
            var haze = Haze(new Color(0.1f, 0.6f, 0.85f, 0.12f), new Color(0.03f, 0.36f, 0.66f, 0.92f), 0.13f);
            Pane(n, new Vector3(13.9f, 7.4f, Pane0), new Vector2(13f, 8.4f), haze, Open);
            Pane(n, new Vector3(-13.1f, 5.6f, Pane0), new Vector2(7.6f, 5.4f), haze, Open);
            Beast(n, SeaGiants.Shark(5.0f, 0), 5.0f, 0.42f, 0.7f, 0f, new Vector3(13.8f, 7.9f, 9.6f), 3.6f, 1.9f, 0.4f, 1f, 1.2f, 8f);
            Beast(n, SeaGiants.Manta(3.4f), 3.4f, 0.05f, 0.5f, 0.03f, new Vector3(13.8f, 6.4f, 9.2f), 3.4f, 1.6f, 0.5f, 4f, 0.9f, 18f);
            Shoal(n, "Yellow Tang", 16, 0.6f, new Vector3(-13.2f, 5.6f, 8.2f), 2.0f, 1.0f, new Vector3(1.6f, 0.9f, 1.0f), 0.7f, r);
            var blue = new Color(0.6f, 0.9f, 1f);
            Lamp(n, new Vector3(12f, 10f, 8f), blue, 12f, 13f, true);
            Lamp(n, new Vector3(16.6f, 9f, 8f), blue, 12f, 11f, true);
            Lamp(n, new Vector3(-13.2f, 7.4f, 7.6f), blue, 9f, 8f, true);

            // two waterfalls beside the gate, a basin under each
            yield return null;
            var fall = new MB { keepFlush = true };
            foreach (float s in new[] { -1f, 1f })
            {
                float fx = s * 7.4f;
                for (int i = 0; i < 46; i++)
                {
                    if (i % 12 == 11) yield return null;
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
            Ground.Add(Put(n, "Falls", fall).GetComponent<MeshRenderer>());

            // the sign over the gate
            var sign = new MB();
            sign.RoundBox(Vector3.zero, new Vector3(10.6f, 2.3f, 0.34f), 0.14f, Cc("6b4a30"), 2);
            sign.RoundBox(new Vector3(0, 0, -0.1f), new Vector3(10.1f, 1.8f, 0.3f), 0.1f, Cc("123a56"), 2);
            foreach (float s in new[] { -1f, 1f }) sign.Tube(new[] { new Vector3(s * 4.2f, 1.1f, 0), new Vector3(s * 3.9f, 2.6f, 0.9f) },
                new[] { 0.09f, 0.09f }, 8, Cc("d8c49a"));
            var sg = Put(n, "Sign", sign, new Vector3(0, 9.0f, -0.6f));
            Locations.Label(sg.transform, "SEA LIFE BAY", new Vector3(0, 0.02f, -0.29f), 180f, 1.42f, Mats.Hex("e8fbff"));

            // palms, and people
            foreach (var (x, z, k) in new[] { (-17f, -16f, 1.1f), (9.5f, -19.5f, 1.1f), (-9.6f, -20f, 1.05f),
                (-19.5f, -4f, 1.1f), (21f, -6f, 1.2f), (27f, -8.6f, 1.1f), (33.5f, -12f, 1.2f), (-25f, -11f, 1.15f),
                    (-31f, -5f, 1.2f), (-36f, -17f, 1.15f), (40f, -4f, 1.2f), (46f, -15f, 1.1f), (-46f, -10f, 1.2f) })
            {
                yield return null;
                var t = Palm(r, k);
                if (t != null) Put(n, "Palm", t, new Vector3(x, -0.05f, z), Rn(r, 0, 360f));
            }
            foreach (var p in new[] { new Vector3(-3.4f, 0.05f, -4.6f), new Vector3(3.4f, 0.05f, -4.6f), new Vector3(-6.4f, 0.05f, -17f),
                new Vector3(6.4f, 0.05f, -17f) }) Lantern(n, p, 0);
            int id = 2;
            foreach (var (x, z, yaw) in new[] { (-1.4f, -7f, 4f), (-2.4f, -7.3f, -6f), (4.6f, -7.4f, 40f), (-3.8f, -12f, 30f),
                (4.8f, -10.5f, -50f), (2.6f, -15.5f, 0f), (3.6f, -15.2f, -8f),
                (-8.6f, -9.4f, 60f), (-3.4f, -18f, 8f) })
            {
                yield return null;
                Visitor(n, id++ * 3, x, z, yaw);
            }
            yield return null;
            Stroller(n, 80, 1.2f, 0.2f, FrontAt + new Vector3(1.6f, 0.07f, -21f), FrontAt + new Vector3(2f, 0.07f, -6f), FrontAt
                + new Vector3(1.8f, 0.07f, 6f));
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

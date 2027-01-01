using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using Work = System.Threading.Tasks.Task;

namespace TF
{
    /// <summary>The Reef Nursery at Coral Cove. A pier runs out from the beach to a block of rock in the sea; stairs lead down into it, and
    /// there you walk between six pens chest-deep in the water: their front is glass, everything else is rock, and over their rim
    /// you look out to sea. (SeaPen: the rules of the pens. Everything here is measured from the back edge of the yard: +z goes out to
    /// sea, y = 0 is the water.)</summary>
    public static partial class Locations
    {
        const float ReefX = -238f, ReefZ = -380f;
        /// <summary>The pier, the walk between the pens, where the stairs start and end, and the end of the walk.</summary>
        const float PierY = HCoast + 0.02f - SeaY, PenFloor = -1.09f, Stair0 = 20.4f, Stair1 = 24.6f, ReefEnd = 39.6f, ReefW = 1.6f,
            PenGlass = 1.75f;
        static readonly Vector3 LookOut = new Vector3(0, 0, 41.2f);
        const float LookR = 2.3f;

        static float PenZ(int row) => Stair1 + 0.7f + SeaPen.Size.x * 0.5f + row * (SeaPen.Size.x + 0.8f);
        static float PillarZ(int i) => i == 0 ? Stair1 + 0.35f : PenZ(i - 1) + SeaPen.Size.x * 0.5f + 0.4f;

        /// <summary>The middle of a pen's floor (its glass box starts a little higher), and how it is turned.</summary>
        static Vector3 PenAt(int n) => new Vector3((n % 2 == 0 ? 1f : -1f) * (PenGlass + SeaPen.Size.z * 0.5f), PenFloor + 0.072f,
            PenZ(n / 2));
        static float PenYaw(int n) => n % 2 == 0 ? -90f : 90f;

        /// <summary>Where the sea has a hole: the rock stands there, and what is behind it lies lower than the waves.</summary>
        static readonly Rect SeaHole = MM(ReefX - 4.05f, ReefZ - 43.4f, ReefX + 4.05f, ReefZ - 22.6f);

        /// <summary>Does a van that stands here (town space) stand in the yard?</summary>
        public static bool InNurseryYard(Vector3 p) => p.x > StationRect.xMin - 4f && p.x < StationRect.xMax + 4f && p.z > StationRect.yMin
            - 4f && p.z < StationRect.yMax + 14f;

        /// <summary>A good place for the van in the yard.</summary>
        public static Vector3 NurseryVan => new Vector3(StationDrive, HCoast, -366f);

        static Vector3 NurseryAt(Vector3 p) => new Vector3(ReefX - p.x, SeaY + p.y, ReefZ - p.z);

        // ------------------------------------------------------------------ the rock
        static Cavern ReefRock()
        {
            var r = new System.Random(61);
            float Rn(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var lumps = new List<(Vector3 c, Vector3 r)>();
            // cliffs where the stairs go down
            foreach (float s in new[] { -1f, 1f })
            {
                lumps.Add((new Vector3(s * 3.6f, -0.2f, 21.6f), new Vector3(1.8f, 1.75f, 1.7f)));
                lumps.Add((new Vector3(s * 3.0f, 0f, 24.2f), new Vector3(1.4f, 0.95f, 1.0f)));
                lumps.Add((new Vector3(s * 5.4f, -0.7f, 24.2f), new Vector3(2.1f, 1.5f, 2.0f)));
                // boulders outside between the pens, and low ones all along
                for (int i = 1; i <= 3; i++)
                    lumps.Add((new Vector3(s * Rn(5.3f, 5.9f), -0.5f, PillarZ(i)),
                        new Vector3(Rn(1.3f, 1.8f), Rn(1.0f, 1.5f), Rn(0.9f, 1.4f))));
                for (int i = 0; i < 3; i++)
                    lumps.Add((new Vector3(s * Rn(7.2f, 8.4f), -1.5f, PenZ(i) + Rn(-1f, 1f)),
                        new Vector3(Rn(1.4f, 2.2f), Rn(0.9f, 1.4f), Rn(1.4f, 2.2f))));
                lumps.Add((new Vector3(s * 3.9f, -0.4f, 43.4f), new Vector3(1.7f, 1.5f, 1.6f)));
            }
            lumps.Add((new Vector3(0.6f, -0.9f, 45.4f), new Vector3(2.6f, 1.25f, 1.4f)));
            lumps.Add((new Vector3(-9.6f, -1.2f, 41.5f), new Vector3(1.6f, 1.9f, 1.5f)));
            lumps.Add((new Vector3(9.9f, -1.4f, 27.5f), new Vector3(1.7f, 1.8f, 1.9f)));
            float Air(Vector3 p, out bool pen)
            {
                pen = false;
                float a = 99f;
                if (p.z > Stair0 - 3f && p.z < ReefEnd + 3f)
                {
                    // the stairs and the walk
                    float floor = Mathf.Lerp(PierY, PenFloor, (p.z - Stair0) / (Stair1 - Stair0)) - 0.16f;
                    a = Mathf.Max(Mathf.Abs(p.x) - ReefW, Mathf.Max(floor - p.y, Mathf.Max(Stair0 - 0.6f - p.z, p.z - ReefEnd - 1f)));
                }
                var l = p - LookOut;
                a = Mathf.Min(a, Mathf.Max(new Vector2(l.x, l.z).magnitude - LookR, PenFloor - 0.16f - p.y));
                if (p.z > Stair1 && p.z < ReefEnd)
                    for (int row = 0; row < 3; row++)
                    {
                        // (a little too small, so that the rock comes right up to the water)
                        float z = Mathf.Abs(p.z - PenZ(row)) - SeaPen.Size.x * 0.5f + 0.05f;
                        float d = Mathf.Max(z, Mathf.Max(Mathf.Abs(p.x) - PenGlass - SeaPen.Size.z + 0.05f, PenFloor + 0.08f - p.y));
                        if (d < a) { a = d; pen = Mathf.Abs(p.x) > PenGlass + 0.5f; }
                    }
                return a;
            }
            var c = new Cavern { seed = 23, bulge = 0.34f, bulgeSize = 1.25f, grain = 0.12f, grainSize = 0.45f, flat = 0.6f };
            c.shape = p =>
            {
                float d = Cavern.Box(p, new Vector3(0, -4.9f, 32.6f), new Vector3(6.2f, 5.02f, 12.0f), 2.1f);
                foreach (var (at, size) in lumps) d = Cavern.Join(d, Cavern.Ell(p, at, size), 0.9f);
                return Mathf.Min(-d, Air(p, out _));
            };
            c.rough = p =>
            {
                float a = Air(p, out bool pen);
                return pen ? 0.45f : Mathf.Clamp01((a - 0.1f) * 1.6f);
            };
            Color dryA = Mats.Hex("75685a"), dryB = Mats.Hex("96866f"), top = Mats.Hex("b3a486"), wet = Mats.Hex("37423a"),
                weed = Mats.Hex("47702e"),
                deepA = Mats.Hex("3f5558"), deepB = Mats.Hex("5d7068"), pink = Mats.Hex("8c5468");
            c.paint = (p, n, open, rnd) =>
            {
                float t = Cavern.Noise(p * 0.55f, 3), u = Cavern.Noise(p * 1.3f, 9);
                var dry = Color.Lerp(Color.Lerp(dryA, dryB, Mathf.SmoothStep(0.25f, 0.75f, t)), top, Mathf.Clamp01((n.y - 0.6f) * 2f)
                    * 0.6f);
                var sea = Color.Lerp(Color.Lerp(deepA, deepB, t), pink, Mathf.SmoothStep(0.6f, 0.8f, u) * 0.7f);
                // the tide line: dark and wet, with weed on it
                float y = p.y + (u - 0.5f) * 0.16f;
                var col = y > 0.3f ? dry : y > 0.1f ? Color.Lerp(wet, dry, (y - 0.1f) * 5f) : y > -0.14f
                    ? Color.Lerp(weed, wet, Mathf.SmoothStep(0.35f, 0.6f, t))
                    : Color.Lerp(sea, weed, Mathf.Clamp01(1f + (y + 0.14f) * 3f));
                return Mats.Shade((Color32)col, Mathf.Lerp(0.62f, 1.05f, open) * (0.94f + 0.12f * rnd));
            };
            return c;
        }

        // ------------------------------------------------------------------ the place
        static System.Collections.IEnumerator Nursery(Transform root, LocInfo info)
        {
            var r = new System.Random(4711);
            float Rf() => (float)r.NextDouble();
            var n = new GameObject("Nursery").transform;
            n.SetParent(root, false);
            n.localPosition = new Vector3(ReefX, SeaY, ReefZ);
            n.localRotation = Quaternion.Euler(0, 180, 0);
            var rock = ReefRock();
            var cut = rock.Quarried(n, "Reef", new Vector3(-12f, -7f, 17.6f), new Vector3(12f, 3f, 48f), 0.25f, 16, true, null,
                Mats.Toon(Color.white, null, false, 0.05f, 0f, "cliff"));
            Work.Run(() => Parallel.For(0, Mathf.Max(2, System.Environment.ProcessorCount / 2), i => cut.Work()));
            var pens = n.gameObject.AddComponent<SeaPens>();
            Color32 wood = C("b08a60"), dark = C("6e5238"), white = C("f2efe6"), teal = C("2f8fa0"), rope = C("d8c8a0"),
                steel = C("5a6570");

            void Block(Vector3 c, Vector3 size, bool people = false, bool ground = false, Quaternion? rot = null)
            {
                var go = new GameObject(ground ? "Deck" : people ? "Rail" : "Solid") { layer = people ? Layers.PlayerBlock : 0 };
                go.transform.SetParent(n, false);
                go.transform.localPosition = c;
                if (rot != null) go.transform.localRotation = rot.Value;
                go.AddComponent<BoxCollider>().size = size;
                if (ground) go.AddComponent<GroundMark>();
            }
            void Planks(MB mb, float x0, float x1, float z0, float z1, float y)
            {
                for (float z = z0; z < z1 - 0.02f; z += 0.3f)
                    mb.Box(new Vector3((x0 + x1) * 0.5f, y - 0.045f, z + 0.15f), new Vector3(x1 - x0, 0.09f, 0.275f),
                        Mats.Shade(wood, 0.86f + 0.2f * Rf()));
            }
            void Post(MB mb, float x, float z, float y0, float y1, float w = 0.1f)
            {
                mb.Cylinder(new Vector3(x, y0, z), y1 - y0, w, w * 0.86f, 8, Mats.Shade(dark, 0.9f + 0.25f * Rf()));
                mb.Sphere(new Vector3(x, y1, z), w * 1.05f, white, 5, 8);
            }
            void Rope(MB mb, params Vector3[] p)
            {
                for (int i = 1; i < p.Length; i++)
                    foreach (float down in new[] { 0.08f, 0.5f })
                    {
                        var l = new List<Vector3>();
                        var w = new List<float>();
                        for (int k = 0; k <= 7; k++)
                        {
                            float t = k / 7f;
                            l.Add(Vector3.Lerp(p[i - 1], p[i], t) + Vector3.down * (down + 0.4f * t * (1f - t)));
                            w.Add(0.022f);
                        }
                        mb.Tube(l, w, 5, rope);
                    }
            }

            // ---- the pier: planks on posts, from the yard over the beach to the rock
            var pier = new MB { keepFlush = true };
            const float W = 1.3f, Z1 = 14f, PW = 3.6f;
            Planks(pier, -W, W, -6f, Z1, PierY);
            Planks(pier, -PW, PW, Z1, Stair0, PierY);
            foreach (float s in new[] { -1f, 1f })
            {
                pier.Box(new Vector3(s * (W - 0.15f), PierY - 0.19f, 5f), new Vector3(0.16f, 0.2f, 18f), dark);
                var line = new List<Vector3>();
                for (float z = 1.4f; z < Z1; z += 3.1f)
                {
                    Post(pier, s * (W + 0.06f), z, -5.4f, PierY + 0.95f);
                    line.Add(new Vector3(s * (W + 0.06f), PierY + 0.95f, z));
                }
                foreach (var q in new[] { new Vector2(W + 0.06f, Z1 - 0.1f), new Vector2(PW + 0.04f, Z1 + 0.05f),
                    new Vector2(PW + 0.04f, 17.2f), new Vector2(PW + 0.04f, Stair0) })
                {
                    Post(pier, s * q.x, q.y, -5.6f, PierY + 0.95f);
                    line.Add(new Vector3(s * q.x, PierY + 0.95f, q.y));
                }
                Rope(pier, line.ToArray());
                foreach (float z in new[] { Z1 + 0.3f, 17.2f, Stair0 - 0.2f }) pier.Box(new Vector3(0, PierY - 0.19f, z),
                    new Vector3(PW * 2f, 0.2f, 0.16f), dark);
                Block(new Vector3(s * (W + 0.12f), PierY + 1.6f, Z1 * 0.5f), new Vector3(0.24f, 3.6f, Z1), true);
                Block(new Vector3(s * (W + PW) * 0.5f, PierY + 1.6f, Z1 - 0.05f), new Vector3(PW - W, 3.6f, 0.24f), true);
                Block(new Vector3(s * (PW + 0.1f), PierY + 1.6f, (Z1 + Stair0) * 0.5f), new Vector3(0.24f, 3.6f, Stair0 - Z1), true);
                Block(new Vector3(s * (ReefW + PW + 0.2f) * 0.5f, PierY + 1.6f, Stair0 + 0.05f),
                    new Vector3(PW + 0.2f - ReefW, 3.6f, 0.24f), true);
                // down the stairs and along the pens
                Block(new Vector3(s * (ReefW + 0.15f), 0.9f, (Stair0 + ReefEnd) * 0.5f), new Vector3(0.3f, 5f, ReefEnd - Stair0), true);
            }
            Block(new Vector3(0, PierY - 0.25f, (Z1 - 6f) * 0.5f), new Vector3(W * 2f, 0.5f, Z1 + 6f), ground: true);
            Block(new Vector3(0, PierY - 0.25f, (Z1 + Stair0) * 0.5f), new Vector3(PW * 2f, 0.5f, Stair0 - Z1), ground: true);
            // the stairs
            const int Steps = 14;
            float rise = (PierY - PenFloor) / Steps, run = (Stair1 - Stair0) / Steps;
            for (int i = 0; i < Steps; i++)
            {
                float y = PierY - rise * (i + 1), z = Stair0 + run * (i + 0.5f);
                pier.Box(new Vector3(0, y - 0.05f, z), new Vector3(ReefW * 2f - 0.04f, 0.1f, run + 0.03f),
                    Mats.Shade(wood, 0.84f + 0.2f * Rf()));
                pier.Box(new Vector3(0, y + rise * 0.5f - 0.05f, z - run * 0.5f), new Vector3(ReefW * 2f - 0.06f, rise, 0.03f),
                    Mats.Shade(dark, 1.05f));
            }
            {
                Vector3 a = new Vector3(0, PierY, Stair0 - 0.02f), b = new Vector3(0, PenFloor, Stair1), d = (b - a).normalized;
                var q = Quaternion.LookRotation(d);
                Block((a + b) * 0.5f + q * Vector3.down * 0.2f, new Vector3(ReefW * 2f, 0.4f, (b - a).magnitude), ground: true, rot: q);
            }
            // the walk, and the round look-out at its end
            Planks(pier, -ReefW, ReefW, Stair1, ReefEnd, PenFloor);
            for (float z = -LookR; z < LookR - 0.02f; z += 0.3f)
            {
                float zz = LookOut.z + z;
                if (zz < ReefEnd - 0.02f) continue;
                float half = Mathf.Sqrt(Mathf.Max(0.05f, LookR * LookR - (z + 0.15f) * (z + 0.15f)));
                pier.Box(new Vector3(0, PenFloor - 0.045f, zz + 0.15f), new Vector3(half * 2f, 0.09f, 0.275f),
                    Mats.Shade(wood, 0.86f + 0.2f * Rf()));
            }
            Block(new Vector3(0, PenFloor - 0.25f, (Stair1 + LookOut.z + LookR) * 0.5f),
                new Vector3(LookR * 2f, 0.5f, LookOut.z + LookR - Stair1), ground: true);
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) * 30f;
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                if (d.z < -0.6f) continue;
                Block(LookOut + d * (LookR + 0.05f) + Vector3.up * 0.9f, new Vector3(1.3f, 5f, 0.3f), true, rot: Quaternion.Euler(0, a, 0));
            }
            foreach (float a in new[] { -52f, 52f })
            {
                var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
                pier.Add(HouseArt.Bench(C("c09060")), LookOut + d * 1.75f + Vector3.up * PenFloor, a + 180f);
                Block(LookOut + d * 1.75f + Vector3.up * (PenFloor + 0.3f), new Vector3(1.6f, 0.6f, 0.5f), rot: Quaternion.Euler(0, a, 0));
            }
            // a telescope on the rail
            var scope = LookOut + new Vector3(0, PenFloor, 1.85f);
            pier.Cylinder(scope, 1.15f, 0.07f, 0.05f, 8, steel);
            pier.Push(scope + Vector3.up * 1.27f, Quaternion.Euler(84f, 0, 0));
            pier.Cylinder(Vector3.down * 0.3f, 0.62f, 0.075f, 0.1f, 10, teal);
            pier.Cylinder(Vector3.up * 0.3f, 0.05f, 0.115f, 0.115f, 10, C("e8c050"));
            pier.Pop();
            Block(scope + Vector3.up * 0.6f, new Vector3(0.25f, 1.2f, 0.25f));
            yield return null;

            // ---- the pens: a rail of wood on the glass, a sill below, the rock between them
            var lampAt = new List<Vector3>();
            for (int p = 0; p < SeaPen.Count; p++)
            {
                float s = p % 2 == 0 ? 1f : -1f, z = PenZ(p / 2), half = SeaPen.Size.x * 0.5f, y0 = PenFloor + 0.1f, y1 = y0
                    + SeaPen.Size.y;
                pier.RoundBox(new Vector3(s * (PenGlass - 0.02f), y1 + 0.03f, z), new Vector3(0.17f, 0.08f, half * 2f + 0.24f), 0.03f,
                    Mats.Shade(wood, 1.08f), 1);
                pier.Box(new Vector3(s * (PenGlass - 0.05f), PenFloor + 0.045f, z), new Vector3(0.12f, 0.15f, half * 2f + 0.1f), teal);
                foreach (float e in new[] { -1f, 1f })
                    pier.Box(new Vector3(s * (PenGlass - 0.03f), (y0 + y1) * 0.5f, z + e * (half + 0.02f)),
                        new Vector3(0.1f, y1 - y0, 0.12f), teal);
                Block(new Vector3(s * (PenGlass + SeaPen.Size.z + 0.5f), -0.4f, z), new Vector3(0.8f, 1.6f, half * 2f + 0.8f));
                info.pens.Add(new TankSlot { spec = SeaPen.Spec(p), pos = NurseryAt(PenAt(p)), yaw = PenYaw(p) + 180f,
                    title = SeaPen.Name(p), glass = q => true,
                    hatch = NurseryAt(new Vector3(s * 0.7f, PenFloor, z)), hatchYaw = PenYaw(p) });
                // before anybody rents it: the same basin with nothing in it but the tide
                var idle = TankView.Build(n, SeaPen.Spec(p), PenAt(p), PenYaw(p), 660 + p);
                idle.Sink(info.pens[p]);
                idle.SetWater(1f, 0f, Water.Salt);
                pens.idle[p] = idle.gameObject;
                // its board
                var bd = new MB();
                bd.RoundBox(Vector3.zero, new Vector3(0.66f, 0.56f, 0.06f), 0.03f, C("7a5636"), 1);
                bd.RoundBox(new Vector3(0, 0, 0.02f), new Vector3(0.58f, 0.48f, 0.05f), 0.02f, C("fbf4e2"), 1);
                var go = EnvArt.Obj("PenBoard", bd, n, new Vector3(s * (ReefW - 0.12f), 0.28f, PillarZ(p / 2)), PenYaw(p), false);
                go.layer = Layers.Interact;
                go.AddComponent<BoxCollider>().size = new Vector3(0.74f, 0.7f, 0.2f);
                var it = go.AddComponent<Interact>();
                it.kind = IK.Pen;
                it.id = p;
                var t = pens.boards[p] = Label(go.transform, "", new Vector3(0, 0, 0.05f), 0, 0.075f, H("2a4a5a"));
                t.rectTransform.sizeDelta = new Vector2(0.56f, 0.46f);
                t.richText = true;
            }
            for (int i = 0; i < 4; i++)
            {
                foreach (float s in new[] { -1f, 1f })
                {
                    Block(new Vector3(s * 2.9f, PenFloor + 0.85f, PillarZ(i)), new Vector3(2.4f, 1.8f, 0.7f));
                    pier.Cylinder(new Vector3(s * 1.72f, -0.4f, PillarZ(i)), 2.75f, 0.085f, 0.07f, 8, Mats.Shade(dark, 1.05f));
                }
                // an arch with a lamp over the walk
                pier.Box(new Vector3(0, 2.3f, PillarZ(i)), new Vector3(3.9f, 0.14f, 0.14f), Mats.Shade(dark, 1.1f));
                foreach (float s in new[] { -1f, 1f })
                {
                    pier.Push(new Vector3(s * 1.42f, 2.02f, PillarZ(i)), Quaternion.Euler(0, 0, s * 45f));
                    pier.Box(Vector3.zero, new Vector3(0.75f, 0.08f, 0.08f), dark);
                    pier.Pop();
                }
                pier.Cylinder(new Vector3(0, 1.98f, PillarZ(i)), 0.3f, 0.012f, 0.012f, 4, steel);
                pier.Cone(new Vector3(0, 1.9f, PillarZ(i)), 0.12f, 0.17f, 10, teal);
                pier.Sphere(new Vector3(0, 1.86f, PillarZ(i)), 0.09f, Mats.NightGlow(C("ffe2a0")), 6, 10);
                lampAt.Add(new Vector3(0, 1.8f, PillarZ(i)));
            }
            // bunting from arch to arch
            string[] flags = { "ff6a5a", "ffd040", "3aa8e0", "f4f0e6", "5ac88a" };
            for (int i = 0; i < 3; i++)
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 a = new Vector3(s * 1.72f, 2.24f, PillarZ(i)), b = new Vector3(s * 1.72f, 2.24f, PillarZ(i + 1));
                    Vector3 On(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (1.1f * t * (1f - t));
                    for (int k = 0; k < 11; k++)
                    {
                        Vector3 u = On(k / 11f), v = On((k + 1) / 11f), m = On((k + 0.5f) / 11f) + Vector3.down * 0.27f;
                        var col = C(flags[(k + i) % flags.Length]);
                        int q = pier.Vert(u, Vector3.right * s, Vector2.zero, col), w = pier.Vert(v, Vector3.right * s, Vector2.zero, col),
                            e = pier.Vert(m, Vector3.right * s, Vector2.zero, col);
                        pier.Tri(q, w, e);
                        pier.Tri(q, e, w);
                    }
                }
            yield return null;

            // ---- the stand of Captain Roe on the platform, and the tub of Sea Life Bay across from it
            Color32 awn = C("2f8fa0"), tub = C("2f7fb0");
            foreach (float x in new[] { 1.75f, 3.35f }) foreach (float z in new[] { 15.7f, 19.1f }) pier.Cylinder(new Vector3(x, PierY, z),
                2.35f, 0.05f, 0.045f, 8, white);
            for (int k = 0; k < 8; k++)
                pier.QuadFace(new Vector3(1.45f, PierY + 2.2f, 15.5f + k * 0.48f), new Vector3(3.55f, PierY + 2.65f, 15.5f + k * 0.48f),
                    new Vector3(3.55f, PierY + 2.65f, 15.98f + k * 0.48f),
                    new Vector3(1.45f, PierY + 2.2f, 15.98f + k * 0.48f), k % 2 == 0 ? awn : white, true);
            pier.RoundBox(new Vector3(1.95f, PierY + 0.48f, 17.4f), new Vector3(0.6f, 0.96f, 2.9f), 0.04f, Mats.Shade(wood, 1.05f), 1);
            pier.RoundBox(new Vector3(1.93f, PierY + 0.99f, 17.4f), new Vector3(0.76f, 0.07f, 3.1f), 0.03f, white, 1);
            Block(new Vector3(1.95f, PierY + 0.55f, 17.4f), new Vector3(0.7f, 1.1f, 3.0f));
            // (on the counter: a jar of roe, a logbook, a bell)
            pier.Cylinder(new Vector3(1.95f, PierY + 1.03f, 16.5f), 0.24f, 0.1f, 0.1f, 10, C("bfe6ec"));
            for (int k = 0; k < 14; k++) pier.Sphere(new Vector3(1.95f + (Rf() - 0.5f) * 0.12f, PierY + 1.08f + Rf() * 0.12f, 16.5f
                + (Rf() - 0.5f) * 0.12f), 0.026f, C("ff8a3a"), 4, 6);
            pier.RoundBox(new Vector3(1.92f, PierY + 1.05f, 17.5f), new Vector3(0.28f, 0.05f, 0.38f), 0.01f, C("8a3a3a"), 1);
            pier.Sphere(new Vector3(1.95f, PierY + 1.06f, 18.3f), new Vector3(0.09f, 0.075f, 0.09f), C("e8c050"), 6, 10);
            SignBoard(n, "CAPTAIN ROE", new Vector3(1.4f, PierY + 2.36f, 17.4f), -90, new Vector2(2.6f, 0.42f), C("22485a"), C("f2efe6"),
                H("ffe9b0"), 0.26f);
            info.keepers.Add(new Keeper { pos = NurseryAt(new Vector3(2.75f, PierY, 17.4f)), yaw = 90, look = 28, store = StoreNursery,
                lines = new[] {
                "Ahoy! Six pens, straight in the sea. Rent one at its board.",
                    "Two of a kind, a bit of food, one night. That's all it takes.",
                "No plants, no pumps, no filters. The tide does all of that.", "Sea Life Bay pays best for what was born right here.",
                "Bag your fish at the van, or they won't enjoy the drive.", "They like it better out here than in a shop. So do I." } });
            pier.RoundBox(new Vector3(-2.75f, PierY + 0.5f, 17.4f), new Vector3(1.35f, 0.9f, 2.3f), 0.12f, tub, 2);
            pier.RoundBox(new Vector3(-2.75f, PierY + 0.95f, 17.4f), new Vector3(1.45f, 0.09f, 2.4f), 0.04f, C("e8eef0"), 1);
            pier.Box(new Vector3(-2.75f, PierY + 0.985f, 17.4f), new Vector3(1.2f, 0.03f, 2.14f), C("3ab0c8"));
            foreach (float z in new[] { 16.6f, 18.2f }) foreach (float x in new[] { -3.3f, -2.2f })
                {
                    pier.Push(new Vector3(x, PierY + 0.14f, z), Quaternion.Euler(0, 0, 90));
                    pier.Cylinder(Vector3.down * 0.05f, 0.1f, 0.14f, 0.14f, 10, C("2a2e34"));
                    pier.Pop();
                }
            var bin = new GameObject("SeaLifeTub") { layer = Layers.Interact };
            bin.transform.SetParent(n, false);
            bin.transform.localPosition = new Vector3(-2.75f, PierY + 0.55f, 17.4f);
            bin.AddComponent<BoxCollider>().size = new Vector3(1.45f, 1.1f, 2.4f);
            var sell = bin.AddComponent<Interact>();
            sell.kind = IK.SellBin;
            sell.id = 1;
            foreach (float z in new[] { 16.1f, 18.7f }) pier.Cylinder(new Vector3(-3.35f, PierY, z), 2.1f, 0.05f, 0.045f, 8, white);
            SignBoard(n, "SEA LIFE BAY BUYS", new Vector3(-3.32f, PierY + 1.95f, 17.4f), 90, new Vector2(2.8f, 0.4f), C("1c6a8a"),
                C("f2efe6"), H("ffffff"), 0.23f);
            SignBoard(n, "", new Vector3(-3.32f, PierY + 1.5f, 17.4f), 90, new Vector2(2.8f, 0.44f), C("fbf4e2"), C("1c6a8a"), H("2a4a5a"),
                0.15f);
            pens.wish = n.GetChild(n.childCount - 1).GetComponentInChildren<TextMeshPro>(true);

            // ---- the way in: a board over the start of the pier, lanterns on it
            foreach (float s in new[] { -1f, 1f }) pier.Cylinder(new Vector3(s * 1.55f, PierY - 0.1f, -5.6f), 3.1f, 0.11f, 0.09f, 8,
                Mats.Shade(dark, 1.05f));
            foreach (float s in new[] { -1f, 1f }) Block(new Vector3(s * 1.55f, PierY + 1.4f, -5.6f), new Vector3(0.25f, 3f, 0.25f));
            SignBoard(n, "REEF NURSERY", new Vector3(0, PierY + 2.75f, -5.6f), 180, new Vector2(3.6f, 0.62f), C("2f8fa0"), C("f2efe6"),
                H("ffffff"), 0.42f);
            foreach (var l in new[] { new Vector3(-1.36f, PierY, 7.6f), new Vector3(1.36f, PierY, Z1 - 0.1f),
                new Vector3(-3.64f, PierY, Stair0), new Vector3(3.64f, PierY, Stair0) })
            {
                pier.Cylinder(l + Vector3.up * 0.9f, 1.5f, 0.045f, 0.04f, 7, steel);
                pier.RoundBox(l + Vector3.up * 2.5f, new Vector3(0.26f, 0.3f, 0.26f), 0.04f, Mats.NightGlow(C("ffe2a0")), 1);
                pier.Cone(l + Vector3.up * 2.66f, 0.13f, 0.21f, 8, teal);
                lampAt.Add(l + Vector3.up * 2.4f);
            }
            foreach (var l in lampAt) info.lamps.Add(NurseryAt(l));
            yield return null;

            // ---- round the reef: floats on a line, a mooring with a boat, corals where it is shallow
            var ring = new List<Vector3>();
            for (int i = 0; i <= 30; i++)
            {
                float a = (-140f + i * 280f / 30f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * 12.5f, 0.02f, 33f + Mathf.Cos(a) * 17f);
                ring.Add(p);
                pier.Sphere(p, new Vector3(0.2f, 0.17f, 0.2f), C(i % 2 == 0 ? "ff6a3a" : "f8f4ea"), 7, 10);
            }
            for (int i = 1; i < ring.Count; i++) pier.Tube(new[] { ring[i - 1], (ring[i - 1] + ring[i]) * 0.5f + Vector3.down * 0.05f,
                ring[i] }, new[] { 0.02f, 0.02f, 0.02f }, 4, rope);
            Moor(root, Boat(r, C("3a8a5a"), 0.95f, false), NurseryAt(new Vector3(-5.6f, 0.07f, 15.5f)), 180, 6f, r);
            Moor(root, Boat(r, C("e8a030"), 1.05f, true), NurseryAt(new Vector3(5.9f, 0.07f, 14.5f)), 0, 6f, r);
            foreach (var c in pier.Cells(16f)) EnvArt.Obj("Nursery", c, n, Vector3.zero, 0, false);

            MB solid = new MB { keepFlush = true }, leaf = new MB { keepFlush = true };
            string[] tones = { "ff7a6a", "ffa04a", "ffd86a", "e070d0", "8ad07a", "ff9ac0", "8a9aff", "5ac8b8" };
            void Grow(Vector3 from, Vector3 dir, float size, float low, float high)
            {
                if (!rock.Hit(from, dir, 6f, out var p, out var nn) || p.y > high || p.y < low) return;
                Sprout(p - nn * 0.04f, (nn + Vector3.up * 0.8f).normalized, size);
            }
            void Sprout(Vector3 p, Vector3 up, float size)
            {
                var col = C(tones[r.Next(tones.Length)]);
                var pale = Color32.Lerp(col, new Color32(255, 255, 255, 255), 0.55f);
                float s = size * (0.7f + 0.7f * Rf());
                switch (r.Next(7))
                {
                    case 0:
                    case 1:
                        for (int k = 0; k < 3; k++) Flora.Staghorn(solid, r, p + new Vector3(Rf() - 0.5f, 0, Rf() - 0.5f) * (s * 0.3f), up,
                            s * 0.32f, s * 0.055f, col, pale, 1);
                        break;
                    case 2: Flora.Brain(solid, r, p, up, s * 0.36f, col, Mats.Shade(col, 0.55f)); break;
                    case 3: Flora.Tubes(solid, r, p, up, 5, s * 0.6f, s * 0.085f, col, pale); break;
                    case 4: Flora.Fan(leaf, r, p, up, Quaternion.Euler(0, Rf() * 180f, 0) * Vector3.right, s * 0.9f, col, 0.15f); break;
                    case 5: Flora.Anemone(solid, leaf, r, p, up, s * 0.36f, Mats.Shade(col, 0.7f), col, pale, 0.25f); break;
                    default:
                        for (int k = 0; k < 5; k++) solid.Sphere(p + new Vector3(Rf() - 0.5f, Rf() * 0.3f, Rf() - 0.5f) * (s * 0.6f), s
                            * (0.1f + 0.1f * Rf()), Mats.Shade(col, 0.85f + 0.25f * Rf()), 6, 9);
                        break;
                }
            }
            // (in the pens they keep to the back and the corners: the middle is for whoever swims there)
            for (int p = 0; p < SeaPen.Count; p++)
            {
                float s = p % 2 == 0 ? 1f : -1f, z = PenZ(p / 2);
                for (int i = 0; i < 15; i++)
                {
                    float u = -1.85f + 3.7f * (i + 0.5f * Rf()) / 15f;
                    Grow(new Vector3(s * (2.9f + 0.3f * Rf()), -0.2f - 0.45f * Rf(), z + u), new Vector3(s, -0.25f - 0.9f * Rf(), u * 0.2f),
                        0.72f, PenFloor + 0.14f, -0.24f);
                }
                foreach (float e in new[] { -1f, 1f })
                    for (int i = 0; i < 4; i++)
                        Grow(new Vector3(s * (2.3f + 0.45f * i), -0.35f - 0.3f * Rf(), z), new Vector3(0.1f * s, -0.16f - 0.3f * Rf(), e),
                            0.5f, PenFloor + 0.14f, -0.24f);
                // stones on the sand, with something growing on them
                for (int i = 0; i < 3; i++)
                {
                    var c = new Vector3(s * (3.55f + 0.3f * Rf()), PenFloor + 0.16f, z - 1.3f + i * 1.3f + 0.5f * (Rf() - 0.5f));
                    float w = 0.2f + 0.16f * Rf();
                    solid.Sphere(c, new Vector3(w, w * 0.75f, w * 1.1f), C(i % 2 == 0 ? "5d7068" : "8c5468"), 6, 9);
                    Sprout(c + Vector3.up * (w * 0.68f), Vector3.up, 0.42f);
                }
            }
            for (int i = 0; i < 230; i++)
            {
                float a = Rf() * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Sin(a) * (5.6f + 4.2f * Rf()), 1.6f, 33f + Mathf.Cos(a) * (10f + 4.5f * Rf()));
                Grow(p, Vector3.down, 1.25f, -3f, -0.95f);
            }
            yield return null;
            var reefy = Mats.Toon(Color.white, null, true, 0.06f, 0f, "reef");
            foreach (var c in solid.Cells(9f)) EnvArt.Obj("NurseryCoral", c, n, Vector3.zero, 0, false, reefy);
            foreach (var c in leaf.Cells(9f)) EnvArt.Obj("NurseryFans", c, n, Vector3.zero, 0, false,
                Flora.Leafy(0.06f, 2f)).GetComponent<MeshRenderer>().shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            yield return null;
            NurseryYard(root, r);
            yield return null;

            // ---- nobody goes swimming in the cove: a line along the water's edge that leaves out the pier
            var shore = new List<Vector3>();
            for (float x = -269f; x <= -198f; x += 3f)
            {
                float z = -374f;
                while (z > -396f && ShoreDist(x, z) > 1.2f) z -= 0.4f;
                shore.Add(new Vector3(x, LandH(x, z) - 0.6f, z));
            }
            var left = shore.FindAll(p => p.x < ReefX - 2.4f);
            var right = shore.FindAll(p => p.x > ReefX + 2.4f);
            left.Add(new Vector3(ReefX - W - 0.1f, left[left.Count - 1].y, left[left.Count - 1].z));
            right.Insert(0, new Vector3(ReefX + W + 0.1f, right[0].y, right[0].z));
            Barrier(root, 5f, left.ToArray());
            Barrier(root, 5f, right.ToArray());

            // ---- the rock, as soon as it is cut
            var pieces = new List<Cavern.Piece>();
            while (!cut.Empty)
                if (!cut.Take(pieces)) { System.Threading.Thread.Sleep(0); yield return null; }
            LoadProf.Mark("nursery");
        }

        /// <summary>The yard on land: a place for the van, the hatchery, nets and barrels.</summary>
        static void NurseryYard(Transform root, System.Random r)
        {
            float Rf() => (float)r.NextDouble();
            var mb = new MB { keepFlush = true };
            float y = HCoast;
            var q = StationRect;
            Color32 slab = C("aaa291"), wood = C("b08a60"), dark = C("6e5238"), white = C("f4f1e8"), teal = C("2f8fa0"), roof = C("2f7f90");
            // the parking: slabs of shell concrete, with room for the van
            var park = MM(StationDrive - 6.4f, q.yMin + 5.5f, q.xMax - 1.2f, q.yMax + 0.1f);
            mb.Box(new Vector3(park.center.x, y - 0.06f, park.center.y), new Vector3(park.width, 0.12f, park.height),
                Mats.Shade(slab, 0.72f));
            for (float x = park.xMin; x < park.xMax - 0.1f; x += 2.5f)
                for (float z = park.yMin; z < park.yMax - 0.1f; z += 2.5f)
                {
                    float w = Mathf.Min(2.5f, park.xMax - x), d = Mathf.Min(2.5f, park.yMax - z);
                    mb.Box(new Vector3(x + w * 0.5f, y - 0.025f, z + d * 0.5f), new Vector3(w - 0.03f, 0.09f, d - 0.03f),
                        Mats.Shade(slab, 0.93f + 0.1f * Rf()));
                }
            // boards from there to the pier
            for (float x = ReefX - 1.3f; x < park.xMin - 0.05f; x += 0.3f)
                mb.Box(new Vector3(x + 0.15f, y - 0.02f, -375.2f), new Vector3(0.275f, 0.09f, 2.4f), Mats.Shade(wood, 0.86f + 0.2f * Rf()));

            // the hatchery
            Vector3 c = new Vector3(-247.6f, y, -368.6f);
            const float W = 9f, D = 6f, H0 = 2.9f;
            mb.Box(c + Vector3.up * (H0 * 0.5f), new Vector3(W, H0, D), white);
            for (float u = -W * 0.5f + 0.25f; u < W * 0.5f; u += 0.5f)
                foreach (float s in new[] { -1f, 1f }) mb.Box(c + new Vector3(u, H0 * 0.5f, s * D * 0.5f), new Vector3(0.06f, H0, 0.05f),
                    Mats.Shade(white, 0.9f));
            mb.Box(c + new Vector3(0, 0.2f, 0), new Vector3(W + 0.12f, 0.4f, D + 0.12f), teal);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 e0 = c + new Vector3(-W * 0.5f - 0.4f, H0 - 0.15f, s * (D * 0.5f + 0.55f)), e1 = e0 + Vector3.right * (W + 0.8f),
                    r0 = c + new Vector3(-W * 0.5f - 0.4f, H0 + 1.75f, 0), r1 = r0 + Vector3.right * (W + 0.8f), up = Vector3.up * 0.13f;
                mb.QuadFace(e0, r0, r1, e1, Mats.Shade(roof, 0.8f), true);
                for (int k = 0; k < 10; k++)
                    mb.QuadFace(Vector3.Lerp(e0, e1, k / 10f) + up, Vector3.Lerp(r0, r1, k / 10f) + up, Vector3.Lerp(r0, r1, (k + 1) / 10f)
                        + up, Vector3.Lerp(e0, e1, (k + 1) / 10f) + up,
                        k % 2 == 0 ? roof : Mats.Shade(roof, 1.14f), true);
                mb.QuadFace(e0, e1, e1 + up, e0 + up, white, true);
                var g = c + new Vector3(s * W * 0.5f, H0 - 0.02f, 0);
                int a = mb.Vert(g + Vector3.back * (D * 0.5f), Vector3.right * s, Vector2.zero, white),
                    b = mb.Vert(g + Vector3.forward * (D * 0.5f), Vector3.right * s, Vector2.zero, white),
                    t = mb.Vert(g + Vector3.up * 1.6f, Vector3.right * s, Vector2.zero, white);
                mb.Tri(a, t, b);
                mb.Tri(a, b, t);
                // a porthole in each gable
                mb.Push(g + new Vector3(s * 0.03f, 0.55f, 0), Quaternion.Euler(0, 0, 90));
                mb.Cylinder(Vector3.down * 0.03f, 0.06f, 0.36f, 0.36f, 18, teal);
                mb.Cylinder(Vector3.down * 0.05f, 0.1f, 0.27f, 0.27f, 18, Mats.Pane(C("9fd8e8"), g.x, s, 7f));
                mb.Pop();
            }
            void Window(float x, float s)
            {
                var p = c + new Vector3(x, 1.65f, s * (D * 0.5f + 0.03f));
                mb.Box(p, new Vector3(1.3f, 1.05f, 0.08f), teal);
                mb.Box(p + Vector3.forward * (s * 0.02f), new Vector3(1.12f, 0.87f, 0.08f), Mats.Pane(C("9fd8e8"), p.x, p.z, 7f));
                mb.Box(p + Vector3.forward * (s * 0.04f), new Vector3(0.05f, 0.87f, 0.07f), teal);
            }
            foreach (float x in new[] { -3f, 3f }) { Window(x, 1f); Window(x, -1f); }
            Window(0.2f, -1f);
            var door = c + new Vector3(0, 0, D * 0.5f + 0.04f);
            mb.Box(door + Vector3.up * 1.1f, new Vector3(1.35f, 2.2f, 0.08f), white);
            mb.Box(door + new Vector3(0, 1.05f, 0.03f), new Vector3(1.1f, 2.05f, 0.08f), teal);
            mb.Sphere(door + new Vector3(0.4f, 1.0f, 0.1f), 0.05f, C("e8c050"), 6, 8);
            mb.Box(door + new Vector3(0, 0.05f, 0.5f), new Vector3(2f, 0.1f, 1f), Mats.Shade(wood, 0.95f));
            SignBoard(root, "REEF NURSERY", c + new Vector3(0, H0 + 0.55f, D * 0.5f + 0.75f), 0, new Vector2(5.4f, 0.85f), C("2f8fa0"),
                C("f4f1e8"), H("ffffff"), 0.6f);
            SignBoard(root, "born in the sea since 1961", c + new Vector3(0, H0 - 0.08f, D * 0.5f + 0.75f), 0, new Vector2(3.9f, 0.34f),
                C("f4f1e8"), C("2f8fa0"), H("2a4a5a"), 0.2f);
            Solid(c + Vector3.up * 2f, new Vector3(W, 4f, D));

            // a tank of sea water on legs beside it
            var tower = c + new Vector3(-0.6f, 0, -6.1f);
            foreach (float x in new[] { -0.9f, 0.9f }) foreach (float z in new[] { -0.9f, 0.9f }) mb.Cylinder(tower + new Vector3(x, 0, z),
                2.2f, 0.08f, 0.07f, 7, dark);
            mb.Cylinder(tower + Vector3.up * 2.2f, 1.9f, 1.35f, 1.35f, 20, C("4fa8c0"));
            foreach (float h in new[] { 2.4f, 3.1f, 3.8f }) mb.Cylinder(tower + Vector3.up * h, 0.07f, 1.39f, 1.39f, 20, C("e8eef0"));
            mb.Cone(tower + Vector3.up * 4.1f, 0.55f, 1.5f, 20, roof);
            mb.Tube(new[] { tower + new Vector3(0, 2.3f, 0), tower + new Vector3(0, 0.3f, 0), tower + new Vector3(0.6f, 0.15f, 1.6f), tower
                + new Vector3(0.6f, 0.4f, 3.2f) },
                new[] { 0.08f, 0.08f, 0.08f, 0.08f }, 7, C("e8eef0"));
            Solid(tower + Vector3.up * 1.6f, new Vector3(2.6f, 3.2f, 2.6f));

            // nets to dry, barrels, crates, a wheelbarrow of buckets
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector3(-243.6f + i * 0.1f, y, -376.4f - i * 1.6f);
                foreach (float s in new[] { -1f, 1f }) mb.Cylinder(p + Vector3.right * (s * 1.5f), 1.7f, 0.05f, 0.04f, 6, dark);
                mb.Box(p + Vector3.up * 1.65f, new Vector3(3.2f, 0.06f, 0.06f), dark);
                for (int k = 0; k <= 12; k++)
                {
                    float u = -1.4f + k * 0.233f, sag = 1.0f + 0.25f * Mathf.Sin(k * 1.3f + i);
                    mb.Tube(new[] { p + new Vector3(u, 1.62f, 0), p + new Vector3(u + 0.05f, 1.62f - sag, 0.08f) },
                        new[] { 0.012f, 0.012f }, 3, C(i == 0 ? "3a9a8a" : "e8a04a"));
                }
                for (int k = 1; k < 6; k++) mb.Tube(new[] { p + new Vector3(-1.4f, 1.62f - k * 0.2f, 0.02f), p
                    + new Vector3(0, 1.56f - k * 0.2f, 0.06f), p + new Vector3(1.4f, 1.62f - k * 0.2f, 0.02f) },
                    new[] { 0.01f, 0.01f, 0.01f }, 3, C(i == 0 ? "3a9a8a" : "e8a04a"));
                Solid(p + Vector3.up * 0.8f, new Vector3(3.3f, 1.6f, 0.2f));
            }
            string[] tone = { "3a8ae0", "e8a030", "5ac88a", "ff6a5a" };
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(-241.8f + (i % 3) * 0.95f, y, -363.4f - (i / 3) * 0.95f);
                if (i % 2 == 0) Put(EnvArt.Barrel(C(tone[i % 4])), p, Rf() * 90f);
                else Put(EnvArt.Crate(Vector3.one * 0.75f, C("b08850")), p, Rf() * 25f);
                Solid(p + Vector3.up * 0.45f, new Vector3(0.8f, 0.9f, 0.8f));
            }
            // an anchor by the way in
            var an = new Vector3(park.xMin - 1.8f, y, q.yMax - 2.2f);
            mb.Cylinder(an, 0.3f, 0.9f, 0.8f, 14, C("b8b0a0"));
            mb.Box(an + Vector3.up * 1.3f, new Vector3(0.13f, 2.0f, 0.13f), C("3a4650"));
            mb.Box(an + Vector3.up * 2.05f, new Vector3(0.95f, 0.12f, 0.12f), C("3a4650"));
            mb.Push(an + Vector3.up * 2.42f, Quaternion.Euler(90, 0, 0));
            mb.Torus(Vector3.zero, 0.15f, 0.04f, 12, 6, C("3a4650"));
            mb.Pop();
            mb.Push(an + Vector3.up * 1.15f, Quaternion.Euler(90, 0, 0));
            for (int k = 0; k < 9; k++)
            {
                float a0 = (20f + k * 15.5f) * Mathf.Deg2Rad, a1 = (20f + (k + 1) * 15.5f) * Mathf.Deg2Rad;
                Vector3 u = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * 0.75f, v = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * 0.75f;
                mb.Tube(new[] { u, v }, new[] { 0.06f, 0.06f }, 6, C("3a4650"));
            }
            mb.Pop();
            Solid(an + Vector3.up * 1.2f, new Vector3(1.5f, 2.4f, 1.2f));
            foreach (var cell in mb.Cells(24f)) EnvArt.Obj("NurseryYard", cell, root, Vector3.zero, 0, false);
        }
    }

    /// <summary>What changes at the nursery: a pen nobody rents shows an empty basin, its board the price, the board over the tub what Sea
    /// Life Bay is looking for today.</summary>
    public sealed class SeaPens : MonoBehaviour
    {
        public static SeaPens I;
        public readonly GameObject[] idle = new GameObject[SeaPen.Count];
        public readonly TextMeshPro[] boards = new TextMeshPro[SeaPen.Count];
        public TextMeshPro wish;
        float next;

        void OnEnable() { I = this; next = 0; }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.4f;
            Refresh();
        }

        /// <summary>The tank of a pen (null: not rented, or the shop is not open for us right now).</summary>
        public static TankRt Rented(int n)
        {
            if (World.I == null || World.I.locId != 0) return null;
            foreach (var t in World.I.tanks.Values) if (t.v != null && SeaPen.Of(t.v.spec) == n) return t;
            return null;
        }

        public void Refresh()
        {
            var m = Meta.I;
            for (int n = 0; n < SeaPen.Count; n++)
            {
                bool there = Rented(n) != null;
                if (idle[n] != null && idle[n].activeSelf == there) idle[n].SetActive(!there);
                if (boards[n] == null || m == null) continue;
                string s = "<size=135%><b>PEN " + (n + 1) + "</b></size>\n" + (SeaPen.Has(m, n) ? "<color=#1c7a5a>" + Short(m.shopName)
                    + "</color>"
                    : "FOR RENT\n<size=125%><b>$" + SeaPen.Price(m).ToString("N0") + "</b></size>"
                        + (m.Level < SeaPen.Level(m) ? "\n<color=#b04a3a>from level " + SeaPen.Level(m) + "</color>" : ""));
                if (boards[n].text != s) boards[n].text = s;
            }
            if (wish == null || m == null) return;
            var w = SeaPen.Wanted(m.day);
            string t2 = w == null ? "" : "Today's favourite: " + w.name + ", born here";
            if (wish.text == t2) return;
            wish.text = t2;
            Locations.FitSign(wish, 2.6f, 0.17f);
        }

        static string Short(string s) => string.IsNullOrEmpty(s) ? "OURS" : s.Length > 16 ? s.Substring(0, 15) + "…" : s;
    }
}

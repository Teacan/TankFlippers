using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The ways of Wildwood Zoo: footpaths, the cobbled lanes the golf carts drive on, and what stands along them.</summary>
    public static partial class Locations
    {
        // The cart lanes: from both cart gates down to the plaza lane, which is the north side of a loop round the middle of the zoo.
        public const float LaneHalf = 1.6f, LoopX = 46.5f, LaneN = 15.2f, LaneS = -39f, CartGateX = 31.6f;
        public const float LaneTop = 0.046f;
        const float LoopR = 5.2f, DropZ = 89.4f;

        /// <summary>The loop's middle line, clockwise seen from above, starting and ending in the plaza (zoo space).</summary>
        public static List<Vector3> ZooLoop()
        {
            var l = new List<Vector3> { new Vector3(0, 0, LaneN) };
            void Corner(float x, float z, float from)
            {
                for (int i = 0; i <= 10; i++)
                {
                    float a = (from - i * 9f) * Mathf.Deg2Rad;
                    l.Add(new Vector3(x + Mathf.Cos(a) * LoopR, 0, z + Mathf.Sin(a) * LoopR));
                }
            }
            Corner(LoopX - LoopR, LaneN - LoopR, 90f);
            Corner(LoopX - LoopR, LaneS + LoopR, 0f);
            Corner(-LoopX + LoopR, LaneS + LoopR, -90f);
            Corner(-LoopX + LoopR, LaneN - LoopR, -180f);
            l.Add(new Vector3(0, 0, LaneN));
            return l;
        }

        static readonly Rect[] zooFootpaths =
        {
            // the promenade down to the lake, the plaza behind it, the ring round the Rainforest House and the way in front of the back
            // pens
            Rect.MinMaxRect(-6.7f, 43.6f, 6.7f, DropZ), Rect.MinMaxRect(-48.4f, 10.2f, 48.4f, 19.2f),
            Rect.MinMaxRect(-19.8f, -11f, -14.9f, 10.2f), Rect.MinMaxRect(14.9f, -11f, 19.8f, 10.2f),
            Rect.MinMaxRect(-42.8f, -16.8f, 42.8f, -11f),
            // beside the lanes: the loop's two sides and its back, the ways down from the cart gates
            Rect.MinMaxRect(-49.4f, -43.4f, -42.8f, 10.2f), Rect.MinMaxRect(42.8f, -43.4f, 49.4f, 10.2f),
            Rect.MinMaxRect(-42.8f, -43.4f, 42.8f, -36.3f),
            Rect.MinMaxRect(-35.8f, 19.2f, -29.7f, DropZ), Rect.MinMaxRect(29.7f, 19.2f, 35.8f, DropZ),
            // across: behind the front pens, and between the middle pens and the lake
            Rect.MinMaxRect(-58.2f, 65.8f, -35.8f, 68.7f), Rect.MinMaxRect(-29.7f, 65.8f, -6.7f, 68.7f),
            Rect.MinMaxRect(6.7f, 65.8f, 29.7f, 68.7f), Rect.MinMaxRect(35.8f, 65.8f, 58.2f, 68.7f),
            Rect.MinMaxRect(-58.2f, 43.6f, -35.8f, 46.6f), Rect.MinMaxRect(-29.7f, 43.6f, -6.7f, 46.6f),
            Rect.MinMaxRect(6.7f, 43.6f, 29.7f, 46.6f), Rect.MinMaxRect(35.8f, 43.6f, 58.2f, 46.6f),
            // the carousel square, the terrace beside the hippos
            Rect.MinMaxRect(37.6f, 46.6f, 57.2f, 65.8f), Rect.MinMaxRect(30.4f, -36.3f, 42.8f, -16.8f),
            // to the doors of the two other houses, and the square in front of the gate
            Rect.MinMaxRect(-31.4f, 6.4f, -24.6f, 10.2f), Rect.MinMaxRect(24.4f, 7.6f, 31.6f, 10.2f),
            Rect.MinMaxRect(-9f, DropZ, 9f, DropZ + 6f)
        };

        /// <summary>The wooden bridge over the lake.</summary>
        static readonly Rect zooBridge = Rect.MinMaxRect(-4.2f, 19.2f, 4.2f, 43.6f);

        /// <summary>True where feet or wheels go: nothing gets planted here.</summary>
        static bool OnZooWay(float x, float z, float m = 0.4f)
        {
            foreach (var q in zooFootpaths)
                if (x > q.xMin - m && x < q.xMax + m && z > q.yMin - m && z < q.yMax + m) return true;
            if (Mathf.Abs(x) < zooBridge.xMax + m && z > zooBridge.yMin && z < zooBridge.yMax) return true;
            return z > DropZ - m && Mathf.Abs(x) < 36.2f + m;
        }

        public static bool OnZooPaving(float x, float z) => OnZooWay(x, z, 0f);

        /// <summary>Inside one of the three houses (or in its doorway), where no cart may go.</summary>
        public static bool CartsOut(Vector3 p) =>
            Mathf.Abs(p.x) < 14.6f && Mathf.Abs(p.z) < 10.5f || p.x > 20.6f && p.x < 35.4f && Mathf.Abs(p.z) < 8.4f
                || new Vector2(p.x + 28f, p.z).magnitude < 8f;

        static void ZooPaths(Transform root, Rect lot, float front)
        {
            var pm = Mats.Toon(Color.white, Tex.Tiles(H("d6bf94"), H("cab084"), H("ac9468"), 4, true), false, 0.12f, 0.03f, "zoopave");
            pm.SetTextureScale(Mats._BaseMap, new Vector2(0.4f, 0.4f));
            var pave = new MB();
            foreach (var q in zooFootpaths)
                pave.Box(new Vector3(q.center.x, -0.02f, q.center.y), new Vector3(q.width, 0.1f, q.height), White);
            var go = Mats.MakeObj("Paving", pave.ToMesh("zoopave"), pm, root, false);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            foreach (var q in zooFootpaths)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(q.center.x, -0.02f, q.center.y);
                bc.size = new Vector3(q.width, 0.1f, q.height);
            }
            var asp = new MB();
            asp.Box(new Vector3(0, -0.035f, (DropZ + front) * 0.5f), new Vector3(72f, 0.1f, front - DropZ), C("565a64"));
            NoShadow(EnvArt.Obj("DropOff", asp, root, Vector3.zero, 0));
            ZooLanes(root);
            ZooMarks(root, front);
        }

        static void NoShadow(GameObject go) =>
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // ------------------------------------------------------------------ the cart lanes
        /// <summary>Where people cross a lane, or two lanes meet: no kerb there (right half of the zoo; the left one is its
        /// mirror).</summary>
        static readonly Rect[] kerbGaps =
        {
            Rect.MinMaxRect(0, LaneN - 3f, 4.6f, LaneN + 3f), Rect.MinMaxRect(15.4f, LaneN - 3f, 19.4f, LaneN),
            Rect.MinMaxRect(25f, LaneN - 3f, 31f, LaneN),
            Rect.MinMaxRect(CartGateX - LaneHalf - 0.1f, LaneN, CartGateX + LaneHalf + 0.1f, LaneN + 3f),
            Rect.MinMaxRect(CartGateX - 3f, 43.6f, CartGateX + 3f, 46.6f), Rect.MinMaxRect(CartGateX - 3f, 65.8f, CartGateX + 3f, 68.7f),
            Rect.MinMaxRect(LoopX - 3f, -15.6f, LoopX + 3f, -12.2f), Rect.MinMaxRect(0, LaneS - 3f, 2.4f, LaneS + 3f),
            Rect.MinMaxRect(29f, LaneS - 3f, 33f, LaneS + 3f)
        };

        static bool KerbGap(Vector3 p)
        {
            foreach (var q in kerbGaps) if (q.Contains(new Vector2(Mathf.Abs(p.x), p.z))) return true;
            return false;
        }

        static void ZooLanes(Transform root)
        {
            var mat = Mats.Toon(Color.white, Tex.Cobbles(H("9c948c"), H("b4a698"), H("6a625c")), false, 0.12f, 0.03f, "zoolane");
            mat.SetTextureScale(Mats._BaseMap, new Vector2(0.72f, 0.72f));
            var ways = new List<List<Vector3>> { ZooLoop() };
            foreach (var s in new[] { -1f, 1f })
                ways.Add(new List<Vector3>
                    { new Vector3(s * CartGateX, 0, DropZ + 0.2f), new Vector3(s * CartGateX, 0, LaneN + LaneHalf) });
            var lane = new MB();
            var kerb = new MB();
            var r = new System.Random(1717);
            foreach (var w in ways)
            {
                Ribbon(lane, w, -LaneHalf, LaneHalf, LaneTop, White);
                foreach (var s in new[] { -1f, 1f }) Kerbs(kerb, w, s * (LaneHalf + 0.1f), r);
            }
            lane.UVFromXZ(0);
            var mesh = lane.ToMesh("zoolane");
            var go = Mats.MakeObj("CartLanes", mesh, mat, root, false);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            EnvArt.Obj("LaneKerbs", kerb, root, Vector3.zero, 0, false);
        }

        /// <summary>A row of kerb stones beside a lane.</summary>
        static void Kerbs(MB mb, List<Vector3> way, float off, System.Random r)
        {
            const float Len = 0.82f;
            var line = new List<Vector3>();
            for (int i = 0; i < way.Count; i++) line.Add(way[i] + RoadNet.Side(way, i) * off);
            float carry = 0;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector3 a = line[i], b = line[i + 1];
                float len = (b - a).magnitude;
                if (len < 0.01f) continue;
                var d = (b - a) / len;
                for (; carry < len; carry += Len)
                {
                    var p = a + d * carry;
                    if (KerbGap(p)) continue;
                    mb.Push(p, Quaternion.LookRotation(d));
                    mb.Box(new Vector3(0, 0.03f, 0), new Vector3(0.2f, 0.09f, Len - 0.05f),
                        Mats.Shade(C("ded4c2"), 0.92f + 0.12f * (float)r.NextDouble()));
                    mb.Pop();
                }
                carry -= len;
            }
        }

        // ------------------------------------------------------------------ painted on the ground
        // every house has its colour: signs, prints on the paths, the writing over the door
        static readonly Color32 HouseBlue = C("2f94bc"), HouseSand = C("e0863a"), HouseGreen = C("3e9a52");

        static void ZooMarks(Transform root, float front)
        {
            var m = new MB();
            // the car park: bays, a crossing from the bus stop to the gate
            for (int i = 0; i < 6; i++)
                m.Box(new Vector3(12.2f + i * 3.1f, 0.02f, DropZ + 3.6f), new Vector3(0.12f, 0.03f, 5.2f), C("f0f0e6"));
            for (float z = DropZ + 6.8f; z < front - 0.4f; z += 1.05f)
                m.Box(new Vector3(0, 0.02f, z), new Vector3(4.2f, 0.03f, 0.52f), C("f0f0e6"));
            // light stones where feet cross the lanes
            void Cross(float x, float z, bool alongX, float half)
            {
                for (float k = -half + 0.25f; k < half; k += 0.62f)
                    m.Box(new Vector3(x + (alongX ? k : 0), LaneTop + 0.004f, z + (alongX ? 0 : k)),
                        new Vector3(alongX ? 0.32f : LaneHalf * 1.9f, 0.014f, alongX ? LaneHalf * 1.9f : 0.32f), C("f2ead8"));
            }
            Cross(0, LaneN, true, 4.4f);
            Cross(0, LaneS, true, 2.2f);
            foreach (var s in new[] { -1f, 1f })
            {
                Cross(s * 31f, LaneS, true, 1.8f);
                Cross(s * LoopX, -13.9f, false, 1.6f);
                Cross(s * CartGateX, 45.1f, false, 1.4f);
                Cross(s * CartGateX, 67.25f, false, 1.4f);
                // arrows: in on the left, round the loop, out on the right (nobody has to)
                foreach (var z in new[] { 82f, 58f, 32f }) LaneArrow(m, new Vector3(s * CartGateX, LaneTop, z), s < 0 ? 180f : 0f);
                LaneArrow(m, new Vector3(s * 24f, LaneTop, LaneN), 90f);
                LaneArrow(m, new Vector3(s * 18f, LaneTop, LaneS), -90f);
                foreach (var z in new[] { 1f, -27f }) LaneArrow(m, new Vector3(s * LoopX, LaneTop, z), s < 0 ? 0f : 180f);
            }
            // prints lead the way: brown ones round the animals, coloured ones to the three houses
            Color32 brown = C("8a6a44");
            for (int i = 0; i < 23; i++) Paw(m, new Vector3(i % 2 == 0 ? -4.6f : -4.0f, 0, 84f - i * 1.7f), 180, brown);
            for (int i = 0; i < 10; i++) Paw(m, new Vector3(i % 2 == 0 ? -17.6f : -17f, 0, 8.6f - i * 1.95f), 180, brown);
            for (int i = 0; i < 24; i++) Paw(m, new Vector3(-38f + i * 3.2f, 0, i % 2 == 0 ? -12.2f : -11.7f), 90, brown);
            for (int i = 0; i < 24; i++) Paw(m, new Vector3(-37f + i * 3.2f, 0, i % 2 == 0 ? -42.3f : -41.8f), 90, brown);
            for (int i = 0; i < 13; i++)
            {
                float z = i % 2 == 0 ? 11.2f : 11.8f;
                Paw(m, new Vector3(-7.4f - i * 1.4f, 0, z), -90, HouseGreen);
                Paw(m, new Vector3(7.4f + i * 1.4f, 0, z), 90, HouseSand);
            }
            for (int i = 0; i < 28; i++)
                Paw(m, new Vector3(i % 2 == 0 ? -34.9f : -34.3f, 0, 86f - i * 2.4f), 180, i % 3 == 0 ? HouseGreen
                    : i % 3 == 1 ? HouseBlue
                    : HouseSand);
            NoShadow(EnvArt.Obj("ZooLines", m, root, Vector3.zero, 0, false));
        }

        static void Paw(MB m, Vector3 p, float yaw, Color32 c)
        {
            m.Push(p, Quaternion.Euler(0, yaw, 0));
            m.Cylinder(new Vector3(0, 0.03f, -0.05f), 0.012f, 0.17f, 0.17f, 14, c);
            for (int k = 0; k < 4; k++)
                m.Cylinder(new Vector3(-0.21f + k * 0.14f, 0.03f, k == 0 || k == 3 ? 0.13f : 0.21f), 0.012f, 0.07f, 0.07f, 10, c);
            m.Pop();
        }

        static void LaneArrow(MB m, Vector3 p, float yaw)
        {
            var c = C("f2ead8");
            m.Push(p + Vector3.up * 0.006f, Quaternion.Euler(0, yaw, 0));
            m.Box(new Vector3(0, 0, -0.35f), new Vector3(0.2f, 0.012f, 1.0f), c);
            int a = m.Vert(new Vector3(-0.42f, 0.006f, 0.12f), Vector3.up, Vector2.zero, c),
                b = m.Vert(new Vector3(0, 0.006f, 0.85f), Vector3.up, Vector2.zero, c),
                d = m.Vert(new Vector3(0.42f, 0.006f, 0.12f), Vector3.up, Vector2.zero, c);
            m.Tri(a, b, d);
            m.Pop();
        }

        // ------------------------------------------------------------------ what stands along the ways
        static void ZooFurniture(Transform root, System.Random r)
        {
            Kiosk(root, "BANANA SPLITS", new Vector3(-40.2f, 0.03f, 11.9f), 0, C("ffe08a"), C("e0a020"), 1);
            Kiosk(root, "LION'S SHARE BURGERS", new Vector3(40.2f, 0.03f, 11.9f), 0, C("e87a4a"), C("c8402e"), 3);
            Kiosk(root, "GIFT SAFARI", new Vector3(5.0f, 0.03f, 72.4f), -90, C("8ac86a"), C("4a9a4a"), 3);
            Kiosk(root, "POPCORN FOR PEOPLE", new Vector3(-5.2f, 0.03f, 48.4f), 90, C("f4d060"), C("d8484a"), 1);
            foreach (var (bx, bz, by) in new[] { (-5.6f, 79.4f, 90f), (5.6f, 76.2f, -90f), (-5.6f, 60.6f, 90f), (5.6f, 60.6f, -90f),
                (-5.6f, 53.4f, 90f), (5.6f, 50.4f, -90f), (-15.6f, 0f, -90f), (15.6f, -5.4f, 90f), (4.2f, -11.5f, 180f),
                (-14.6f, -11.5f, 180f),
                (-43.4f, 4f, -90f), (-43.4f, -5f, -90f), (43.4f, 4f, 90f), (43.4f, -5f, 90f), (-36.4f, 11.0f, 0f), (36.2f, 11.0f, 0f),
                (-57.4f, 67.2f, 90f), (57.4f, 67.2f, -90f), (-57.4f, 45.1f, 90f), (57.4f, 45.1f, -90f), (-24.6f, -11.5f, 180f),
                (24.6f, -11.5f, 180f),
                (-38.4f, -11.5f, 180f), (38.4f, -11.5f, 180f), (-12f, -36.9f, 180f), (12f, -36.9f, 180f), (-25f, -36.9f, 180f),
                (25f, -36.9f, 180f),
                (-43.4f, -24f, -90f), (43.4f, -24f, 90f), (-35.2f, 30f, 90f), (35.2f, 37f, -90f), (-35.2f, 57f, 90f), (35.2f, 74f, -90f) })
                EnvArt.Obj("Bench", HouseArt.Bench(C("8a5a34")), root, new Vector3(bx, 0.03f, bz), by);
            foreach (var (lx, lz, ly) in new[] { (-6.2f, 58.0f, 90f), (6.2f, 58.0f, -90f), (-6.2f, 70.2f, 90f), (6.2f, 69.4f, -90f),
                (-6.2f, 84.6f, 90f), (6.2f, 84.6f, -90f), (-20.4f, 10.7f, 0f), (20.4f, 10.7f, 0f), (-15.4f, -11.4f, 180f),
                (15.4f, -11.4f, 180f), (-35.3f, 21.4f, -90f), (35.3f, 21.4f, 90f), (-35.3f, 38.4f, -90f), (35.3f, 38.4f, 90f),
                (-35.3f, 54.4f, -90f), (35.3f, 54.4f, 90f), (-35.3f, 72.4f, -90f), (35.3f, 72.4f, 90f), (-42.6f, 9.6f, 90f),
                (42.6f, 9.6f, -90f),
                (-43.2f, -10.4f, 90f), (43.2f, -10.4f, -90f), (-31f, -11.4f, 180f), (31f, -11.4f, 180f), (-43.2f, -29f, 90f),
                (43.2f, -29f, -90f),
                (-19f, -36.7f, 180f), (19f, -36.7f, 180f), (-36f, -36.7f, 180f), (36f, -36.7f, 180f), (0f, -36.7f, 180f) })
                EnvArt.Obj("ZooLight", HouseArt.StreetLight(false), root, new Vector3(lx, 0, lz), ly, false);
            foreach (var (tx, tz) in new[] { (-12.9f, 86.4f), (13.0f, 86.4f), (-23.6f, 9.4f), (23.4f, 9.4f), (-32.4f, 9.4f), (32.6f, 9.4f),
                (-8.4f, 18.4f), (8.4f, 18.4f), (-8.2f, 44.4f), (8.2f, 44.4f) })
                EnvArt.Obj("Planter", HouseArt.Planter(r, C("7a5636")), root, new Vector3(tx, 0, tz), 0);
            foreach (var (bx, bz) in new[] { (-20.6f, 18.4f), (20.6f, 18.4f), (-44.6f, 18.4f), (44.6f, 18.4f), (-14.2f, -11.1f),
                (27.8f, -11.2f),
                (-7.4f, -36.8f), (7.4f, -36.8f), (-6.1f, 65.2f), (6.1f, 47.4f) })
                EnvArt.Obj("ZooBin", TrashBin(C("6a5a3a")), root, new Vector3(bx, 0.03f, bz), 0);
            Balloons(root, new Vector3(5.2f, 0.03f, 80.4f), -70f);
            Fountain(root, new Vector3(0, 0, 56f));
            SignPost(root, new Vector3(-5.6f, 0.03f, 64.2f), ("AQUARIUMS", 90, HouseBlue), ("VIVARIUMS", 75, HouseGreen),
                ("TERRARIUMS", 60, HouseSand),
                ("SEA LIONS", 132, C("4a7a94")), ("RHINOS", 172, C("8a8a94")));
            SignPost(root, new Vector3(5.6f, 0.03f, 64.2f), ("CAPYBARAS", 48, C("a8703a")), ("CAROUSEL", 8, C("d86a9a")),
                ("KANGAROOS", -14, C("b07040")), ("LAKE", 90, C("3a94b8")));
            SignPost(root, new Vector3(-5.4f, 0.03f, 18.8f), ("VIVARIUMS", 158, HouseGreen), ("AQUARIUMS", 70, HouseBlue),
                ("TERRARIUMS", 18, HouseSand), ("LIONS", 105, C("b8602c")), ("TIGERS", 118, C("d0682a")));
            SignPost(root, new Vector3(5.4f, 0.03f, 18.8f), ("PANDAS", 95, C("3a3a44")), ("HIPPOS", 68, C("8c6a90")),
                ("BEARS", 60, C("7a5636")),
                ("MONKEYS", 14, C("8a5a34")), ("PENGUINS", 166, C("2f7fb0")), ("GOAT MOUNTAIN", 86, C("8a8478")));
            SignPost(root, new Vector3(-27.6f, 0.03f, 19.4f), ("VIVARIUMS", 75, HouseGreen), ("AQUARIUMS", 20, HouseBlue),
                ("TERRARIUMS", 8, HouseSand), ("PEACOCKS", 215, C("2a9a9a")), ("PETTING FARM", -100, C("c85a5a")));
            SignPost(root, new Vector3(27.6f, 0.03f, 19.4f), ("TERRARIUMS", 105, HouseSand), ("AQUARIUMS", 160, HouseBlue),
                ("VIVARIUMS", 172, HouseGreen), ("RED PANDAS", -40, C("c04a2a")), ("KANGAROOS", -80, C("b07040")));
        }

        /// <summary>A cart full of balloons.</summary>
        static void Balloons(Transform root, Vector3 at, float yaw)
        {
            var b = new MB();
            b.Box(new Vector3(0, 0.55f, 0), new Vector3(1.0f, 0.7f, 0.6f), C("e0563a"));
            b.Box(new Vector3(0, 0.94f, 0), new Vector3(1.1f, 0.06f, 0.7f), C("ffd23f"));
            foreach (var x in new[] { -0.4f, 0.4f })
            {
                b.Push(new Vector3(x, 0.2f, 0.33f), Quaternion.Euler(90, 0, 0));
                b.Cylinder(new Vector3(0, -0.03f, 0), 0.06f, 0.2f, 0.2f, 14, C("3a3a40"));
                b.Pop();
            }
            Color32[] bc = { C("ff5a5a"), C("ffd23f"), C("4ac86a"), C("4aa8f0"), C("ff8ad0"), C("a878f0"), C("ff9a3a") };
            for (int i = 0; i < 15; i++)
            {
                float a = i * 2.4f, q = 0.16f + 0.05f * i;
                var p = new Vector3(Mathf.Cos(a) * q, 2.5f + 0.34f * Mathf.Sin(i * 1.9f) + 0.02f * i, Mathf.Sin(a) * q);
                b.Sphere(p, new Vector3(0.2f, 0.25f, 0.2f), bc[i % 7], 8, 10);
                b.Cone(p + Vector3.up * -0.29f, 0.06f, 0.035f, 6, bc[i % 7]);
                b.Tube(new[] { p + Vector3.up * -0.27f, new Vector3(0, 0.98f, 0) }, new[] { 0.005f, 0.005f }, 3, C("f4f4f0"));
            }
            EnvArt.Obj("Balloons", b, root, at, yaw, false).AddComponent<BoxCollider>().center = new Vector3(0, 0.6f, 0);
        }

        /// <summary>The fountain in the promenade: two bowls and a golden elephant that spouts.</summary>
        static void Fountain(Transform root, Vector3 c)
        {
            var b = new MB();
            Color32 stone = C("d8ccb4"), water = C("7ad0e4");
            b.Cylinder(c, 0.12f, 2.75f, 2.7f, 36, Mats.Shade(stone, 0.92f));
            b.Push(c + Vector3.up * 0.46f);
            b.Torus(Vector3.zero, 2.35f, 0.17f, 40, 9, stone);
            b.Pop();
            b.Cylinder(c + Vector3.up * 0.1f, 0.36f, 2.42f, 2.42f, 36, Mats.Shade(stone, 0.86f));
            b.Cylinder(c + Vector3.up * 0.44f, 0.03f, 2.22f, 2.22f, 36, water);
            b.Cylinder(c + Vector3.up * 0.4f, 0.85f, 0.34f, 0.22f, 16, stone);
            b.Cylinder(c + Vector3.up * 1.2f, 0.22f, 0.4f, 1.05f, 28, stone);
            b.Cylinder(c + Vector3.up * 1.4f, 0.03f, 0.92f, 0.92f, 28, water);
            b.Cylinder(c + Vector3.up * 1.4f, 0.24f, 0.3f, 0.26f, 14, stone);
            ZooArt.Statue(b, ZooArt.Kind.Elephant, c + Vector3.up * 1.62f, 0f, 0.3f, C("e8b83c"));
            var go = EnvArt.Obj("ZooFountain", b, root, Vector3.zero, 0, false);
            var cc = go.AddComponent<CapsuleCollider>();
            cc.center = c + Vector3.up * 0.3f;
            cc.radius = 2.5f;
            cc.height = 6.2f;
        }

        /// <summary>Where visitors stop and look, all over the grounds.</summary>
        static void ZooVisitSpots(LocInfo info)
        {
            var l = new List<Vector3>();
            void At(float x, float z) => l.Add(new Vector3(x, 0, z));
            // the promenade and the bridge
            foreach (var (x, z) in new[] { (-5.4f, 73.6f), (-5.2f, 81.6f), (4.4f, 74.8f), (5.0f, 83.8f), (-3.6f, 61.2f), (3.8f, 62.6f),
                (-5.4f, 57.6f),
                (5.4f, 54.2f), (-2.2f, 69.6f), (-3.4f, 38.4f), (3.4f, 34.0f), (-3.4f, 27.0f), (3.4f, 23.6f) }) At(x, z);
            // the ways across, beside the lanes, along the pens at the back
            foreach (var s in new[] { -1f, 1f })
                foreach (var (x, z) in new[] { (12.0f, 67.0f), (18.6f, 67.6f), (24.4f, 66.8f), (40.6f, 67.2f), (47.6f, 67.6f),
                    (53.6f, 66.8f),
                    (11.0f, 45.2f), (17.6f, 45.8f), (24.6f, 45.0f), (40.6f, 45.4f), (47.0f, 44.8f), (53.6f, 45.4f),
                    (34.4f, 26.0f), (34.6f, 33.4f), (34.4f, 40.6f), (34.6f, 50.4f), (34.4f, 60.4f), (34.6f, 71.4f), (34.4f, 80.4f),
                    (11.6f, 17.9f), (17.0f, 18.2f), (25.2f, 17.8f), (38.4f, 18.0f), (10.6f, 12.4f), (22.4f, 12.0f), (18.6f, -7.6f),
                    (16.2f, -9.6f),
                    (43.6f, 12.0f), (43.8f, 6.0f), (43.8f, -2.6f), (43.6f, -8.0f), (48.9f, 5.0f), (48.9f, -6.0f),
                    (12.4f, -16.1f), (18.8f, -16.0f), (25.4f, -16.2f), (34.6f, -16.2f), (39.6f, -16.1f), (24.4f, -12.7f),
                    (7.4f, -42.4f), (14.6f, -42.6f), (27.6f, -42.5f), (35.0f, -42.6f), (41.6f, -42.4f), (48.4f, -42.4f), (20.6f, -37.0f) })
                    At(s * x, z);
            // the food terrace
            foreach (var (x, z) in new[] { (34.4f, -20.4f), (34.4f, -26.4f), (34.4f, -32.4f), (38.8f, -23.2f), (38.8f, -28.6f),
                (39.2f, -34.6f), (38.8f, -18.2f) })
                At(x, z);
            At(-0.4f, -16.2f);
            At(3.4f, -16.1f);
            At(0.4f, -42.5f);
            info.visitSpots.AddRange(l);
        }

        // ------------------------------------------------------------------ lawns: trees, bushes, flower beds
        static void ZooGreens(Transform root, System.Random r)
        {
            MB Big(int i, float size) =>
                NatureArt.Tree(i % 3 == 0 ? NatureArt.Kind.Pine : NatureArt.Kind.Round, new System.Random(r.Next()),
                    false, size) ?? Tree(new System.Random(r.Next()));
            // the lawns beside the two houses, the corners by the plaza, the strips beside the loop, both ends of the car park
            var spots = new[] { (-38.4f, -7.6f), (-41.4f, 0.4f), (-37.6f, 6.6f), (38.8f, -7.8f), (41.0f, 1.2f), (37.4f, 7.2f),
                (-52.4f, 16.8f),
                (-56.6f, 13.0f), (52.2f, 17.2f), (56.8f, 13.2f), (-41.6f, -4.4f), (41.4f, -4.6f), (-52.6f, -15.4f), (-56.8f, -19.6f),
                (-52.4f, -24.8f),
                (-56.4f, -30.2f), (-52.8f, -35.6f), (-57.0f, -40.2f), (52.6f, -15.8f), (56.6f, -20.4f), (52.4f, -26.0f), (56.8f, -31.4f),
                (52.6f, -36.2f),
                (57.0f, -40.8f), (-39.6f, 93.2f), (-46.4f, 97.6f), (-55.4f, 94.6f), (-51.0f, 103.4f), (40.0f, 94.4f), (46.8f, 101.8f),
                (54.8f, 96.0f),
                (50.2f, 93.2f) };
            for (int i = 0; i < spots.Length; i++)
                TreeObj(root, Big(i, 0.9f + 0.5f * (float)r.NextDouble()), new Vector3(spots[i].Item1, 0, spots[i].Item2),
                    (float)r.NextDouble() * 360f);
            var fl = new MB();
            foreach (var (x, z, len, yaw) in new[] { (-44.0f, 95.5f, 9f, 0f), (44.0f, 96.5f, 9f, 0f), (-54.0f, 18.4f, 7f, 0f),
                (54.0f, 18.4f, 7f, 0f),
                (-39.4f, 9.6f, 5.6f, 0f), (39.4f, 9.6f, 5.6f, 0f), (-36.6f, -10.4f, 9f, 0f), (36.8f, -10.4f, 9f, 0f),
                (-50.3f, -21f, 10f, 90f),
                (50.3f, -21f, 10f, 90f), (-50.3f, -33f, 8f, 90f), (50.3f, -33f, 8f, 90f), (-21f, 20.0f, 13f, 0f), (21f, 20.0f, 13f, 0f) })
            {
                fl.Push(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0));
                HouseArt.Flowers(fl, Vector3.zero, len, 0.8f, r);
                fl.Pop();
            }
            EnvArt.Obj("ZooFlowers", fl, root, Vector3.zero, 0, false);
        }
    }
}

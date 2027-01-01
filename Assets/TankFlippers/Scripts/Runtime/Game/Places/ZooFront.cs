using System.Collections.Generic;
using UnityEngine;
using Kind = TF.ZooArt.Kind;

namespace TF
{
    /// <summary>The street side of Wildwood Zoo: the car park with the crew's van and the golf carts, the gate, the two cart gates, the
    /// hedge.</summary>
    public static partial class Locations
    {
        /// <summary>Where the golf carts stand when the crew arrives (zoo space), all looking towards the cart gate.</summary>
        public static readonly Vector3 CartRow = new Vector3(-20.6f, 0, DropZ + 2.0f);
        public const float CartPitch = 2.4f, CartRowYaw = -90f;

        /// <summary>A flag on its pole, waving.</summary>
        static void Flag(Transform root, Vector3 at, Color32 c)
        {
            var p = new MB();
            p.Cylinder(Vector3.zero, 6.4f, 0.06f, 0.045f, 8, C("d4dce2"));
            p.Sphere(new Vector3(0, 6.45f, 0), 0.1f, C("ffd23f"), 6, 8);
            EnvArt.Obj("FlagPole", p, root, at, 0, false);
            var f = new MB();
            var a = new List<Vector3>();
            var b = new List<Vector3>();
            var ca = new List<Color32>();
            var cb = new List<Color32>();
            for (int i = 0; i <= 8; i++)
            {
                float u = i / 8f;
                a.Add(new Vector3(0, -0.12f * u * u, -u * 1.9f));
                b.Add(new Vector3(0, -1.15f - 0.2f * u * u, -u * 1.9f));
                ca.Add(c);
                cb.Add(Mats.Shade(c, 0.86f));
            }
            f.Strip(a, b, ca, cb);
            var go = EnvArt.Obj("Flag", f, root, at + new Vector3(0, 6.3f, 0), 70f, false);
            var mpb = new MaterialPropertyBlock();
            mpb.SetFloat(Mats._SwimAmp, 0.22f);
            mpb.SetFloat(Mats._SwimFreq, 3.2f);
            mpb.SetFloat(Mats._SwimSpeed, 5f);
            mpb.SetFloat(Mats._SwimPhase, at.x);
            mpb.SetFloat(Mats._SwimHead, 0f);
            mpb.SetFloat(Mats._SwimTail, -1.9f);
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        }

        // ------------------------------------------------------------------ gate, huts, the hedge along the street
        static void ZooEntrance(Transform root, System.Random r)
        {
            ZooGate(root, r);
            ZooHut(root, new Vector3(10.2f, 0, ZooGateZ - 0.6f), 0, "TICKETS", C("c8402e"));
            ZooHut(root, new Vector3(-10.2f, 0, ZooGateZ - 0.6f), 0, "LOST PARENTS", C("2f7fb0"));
            Color32[] fcs = { C("e0563a"), C("ffd23f"), C("4aa85a"), C("2f94bc") };
            float hz = ZooGateZ - 0.4f;
            foreach (var s in new[] { -1f, 1f })
            {
                ZooHedge(root, r, s * 12.2f, hz, s * 29.2f, hz, 1.15f);
                ZooHedge(root, r, s * 34.2f, hz, s * 58.8f, hz, 1.15f);
                var cols = ZCols(root, "HedgeCol");
                ZBox(cols, new Vector3(s * 7.4f, 0, hz + 0.1f), new Vector3(s * 29.6f, 0, hz + 0.1f), 0, 5f, 0.5f);
                ZBox(cols, new Vector3(s * 33.6f, 0, hz + 0.1f), new Vector3(s * 59.2f, 0, hz + 0.1f), 0, 5f, 0.5f);
                var fl = new MB();
                HouseArt.Flowers(fl, new Vector3(s * 20.6f, 0, hz + 0.9f), 17f, 0.8f, r);
                HouseArt.Flowers(fl, new Vector3(s * 46.5f, 0, hz + 0.9f), 24f, 0.8f, r);
                EnvArt.Obj("FrontFlowers", fl, root, Vector3.zero, 0, false);
                for (int i = 0; i < 4; i++) Flag(root, new Vector3(s * (14.4f + i * 4.6f), 0, hz + 1.4f), fcs[(i + (s > 0 ? 2 : 0)) % 4]);
                for (int i = 0; i < 4; i++) Flag(root, new Vector3(s * (38.4f + i * 5.6f), 0, hz + 1.4f), fcs[(i + (s > 0 ? 3 : 1)) % 4]);
                CartGate(root, s);
            }
            Topiary(root, r, new Vector3(0, 0, 77.4f));
            ZooMap(root, new Vector3(-5.4f, 0.03f, ZooGateZ - 4.4f), 62);
        }

        /// <summary>The topiary elephant in its flower bed.</summary>
        static void Topiary(Transform root, System.Random r, Vector3 c)
        {
            var bed = new MB();
            bed.Cylinder(c, 0.42f, 2.5f, 2.42f, 32, ZooStone);
            bed.Cylinder(c + Vector3.up * 0.3f, 0.14f, 2.25f, 2.25f, 32, C("6a4a32"));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f;
                HouseArt.Flowers(bed, c + new Vector3(Mathf.Cos(a) * 1.95f, 0.42f, Mathf.Sin(a) * 1.95f), 0.8f, 0.6f, r);
            }
            var bo = EnvArt.Obj("TopiaryBed", bed, root, Vector3.zero, 0, false);
            var bc = bo.AddComponent<CapsuleCollider>();
            bc.center = c + Vector3.up * 0.3f;
            bc.radius = 2.5f;
            bc.height = 6.2f;
            var tp = new MB();
            ZooArt.Statue(tp, Kind.Elephant, c + Vector3.up * 0.4f, 18f, 0.78f, C("56a03e"));
            for (int i = 0; i < tp.UV.Count; i++) tp.UV[i] *= 1.4f;
            EnvArt.Obj("Topiary", tp, root, Vector3.zero, 0, false, HouseArt.HedgeMat);
        }

        /// <summary>The zoo map: the grounds at 1 : 60.</summary>
        static void ZooMap(Transform root, Vector3 pos, float yaw)
        {
            var m = new MB();
            foreach (var sx in new[] { -1.2f, 1.2f }) m.Cylinder(new Vector3(sx, 0, 0), 3.3f, 0.07f, 0.07f, 8, C("7a5636"));
            m.RoundBox(new Vector3(0, 2.0f, 0), new Vector3(2.5f, 2.9f, 0.1f), 0.04f, C("f4ecd2"), 1);
            const float K = 1f / 58f, Mid = 14f;
            // (seen from the front the map's right is the visitor's right when they walk in: zoo -x)
            void Pl(float x0, float z0, float x1, float z1, Color32 c, float lift = 0.07f) =>
                m.Box(new Vector3(-(x0 + x1) * 0.5f * K, 2.0f - ((z0 + z1) * 0.5f - Mid) * K, lift),
                    new Vector3(Mathf.Abs(x1 - x0) * K, Mathf.Abs(z1 - z0) * K, 0.02f), c);
            Pl(-59, ZooBack, 59, DropZ, C("a8dc9a"), 0.055f);
            Color32 way = C("e6d8bc");
            foreach (var q in zooFootpaths) Pl(q.xMin, q.yMin, q.xMax, Mathf.Min(q.yMax, DropZ), way, 0.062f);
            // the houses
            Pl(-14, -10, 14, 10, HouseBlue);
            Pl(21, -8, 35, 8, HouseSand);
            Pl(-35, -7, -21, 7, HouseGreen);
            // the front: elephants, giraffes, farm, kangaroos
            Pl(-29, 69, -7, 85, C("8a98ac"));
            Pl(7, 69, 29, 85, C("e8b050"));
            Pl(-58, 69, -36, 85, C("e07a7a"));
            Pl(36, 69, 58, 85, C("c88a58"));
            // sea lions, capybaras, rhinos, carousel
            Pl(-29, 47, -7, 65, C("4a94c8"));
            Pl(7, 47, 29, 65, C("a8b46a"));
            Pl(-58, 47, -36, 65, C("a8a8b0"));
            Pl(36, 47, 58, 65, C("f0a0c8"));
            // the lake with its bridge, peacocks, red pandas
            Pl(-28, 22, -4, 42, C("6ab8d8"));
            Pl(4, 22, 28, 42, C("6ab8d8"));
            Pl(-58, 22, -36, 43, C("5ab09a"));
            Pl(36, 22, 58, 43, C("c8583a"));
            // beside the loop
            Pl(-58, 0, -50, 10, C("ff8fa8"));
            Pl(-58, -11, -50, -1, C("bfe4f4"));
            Pl(50, 0, 58, 10, C("8a5a34"));
            Pl(50, -11, 58, -1, C("d8b07c"));
            // behind the houses, and right at the back
            Pl(-29, -35, -11, -18, C("c8702c"));
            Pl(-9, -35, 9, -18, C("6aa23a"));
            Pl(11, -35, 29, -18, C("8c6a90"));
            Pl(-58, -58, -22, -44, C("e8873a"));
            Pl(-20, -58, 20, -44, C("b8b0a0"));
            Pl(22, -58, 58, -44, C("7a5a40"));
            Pl(-6.8f, 82f, -4.2f, 84.6f, C("e0402e"), 0.08f);
            EnvArt.Obj("ZooMap", m, root, pos, yaw);
            Label(root, "YOU ARE HERE. THE LION IS NOT.", pos + Vector3.up * 3.62f, yaw, 0.17f, H("2e4a30"));
        }

        /// <summary>Where golf cart `i` waits (zoo space).</summary>
        public static void CartHome(int i, out Vector3 pos, out float yaw)
        {
            pos = CartRow + new Vector3(0, 0, i * CartPitch);
            pos.y = CartFloor(pos.z);
            yaw = CartRowYaw;
        }

        /// <summary>The ground under a cart's wheels: cobbles and paving in the zoo, a little lower on the car park's asphalt.</summary>
        public static float CartFloor(float z) => Mathf.Lerp(LaneTop, 0.016f, Mathf.Clamp01((z - DropZ + 0.4f) / 0.8f));

        /// <summary>A cart gate: two posts, a board over the lane and a boom that opens for carts and people, not for the van.</summary>
        static void CartGate(Transform root, float side)
        {
            float x = side * CartGateX, z = ZooGateZ - 0.3f, hw = LaneHalf + 0.36f;
            var mb = new MB();
            foreach (var s in new[] { -1f, 1f })
            {
                mb.RoundBox(new Vector3(s * hw, 1.45f, 0), new Vector3(0.5f, 2.9f, 0.5f), 0.06f, C("b8ae98"), 1);
                mb.RoundBox(new Vector3(s * hw, 2.95f, 0), new Vector3(0.62f, 0.14f, 0.62f), 0.04f, C("d8ccb4"), 1);
                mb.Sphere(new Vector3(s * hw, 3.12f, 0), 0.17f, C("e8b83c"), 8, 10);
            }
            mb.RoundBox(new Vector3(0, 2.62f, 0), new Vector3(hw * 2f - 0.4f, 0.62f, 0.14f), 0.05f, C("2e5a34"), 1);
            var go = EnvArt.Obj("CartGate", mb, root, new Vector3(x, 0, z), 0, false);
            foreach (var s in new[] { -1f, 1f })
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(s * hw, 2.5f, 0);
                bc.size = new Vector3(0.5f, 5f, 0.5f);
            }
            Label(go.transform, side < 0 ? "CARTS IN" : "CARTS THIS WAY", new Vector3(0, 2.63f, 0.09f), 0, 0.36f, H("ffe9a8"));
            Label(go.transform, side < 0 ? "MIND THE LIONS" : "CARTS OUT", new Vector3(0, 2.63f, -0.09f), 180, 0.36f, H("ffe9a8"));
            var arm = new MB();
            for (int i = 0; i < 7; i++)
                arm.Box(new Vector3(0.24f + i * 0.46f, 0, 0), new Vector3(0.46f, 0.11f, 0.07f), i % 2 == 0 ? C("e0402e") : C("f6f2ea"));
            arm.Cylinder(new Vector3(0, -0.12f, 0), 0.24f, 0.16f, 0.16f, 12, C("4a5058"));
            var boom = EnvArt.Obj("Boom", arm, go.transform, new Vector3(-LaneHalf - 0.05f, 1.0f, 0.32f), 0, false);
            boom.AddComponent<CartBoom>().Setup(go.transform, !Scenic);
        }

        // ------------------------------------------------------------------ the car park
        static void ZooDropOff(Transform root, LocInfo info, System.Random r, float front)
        {
            var bs = new MB();
            TownArt.BusStop(bs, Vector3.zero, 0);
            var bso = EnvArt.Obj("ZooBus", bs, root, new Vector3(7.6f, 0, front - 1.9f), 0, false);
            var bc = bso.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 1.2f, -0.6f);
            bc.size = new Vector3(3.5f, 2.4f, 0.3f);
            Color32[] cc = { C("4a8ad8"), C("f0c040"), C("d8484a"), C("58b878") };
            var co = ZCols(root, "ParkedCars");
            int ci = 0;
            foreach (var i in new[] { 0, 1, 3, 4 })
            {
                float x = 13.75f + i * 3.1f;
                int style = r.Next(4);
                CarArt.Park(root, CarArt.Full(style, cc[ci++], style == 3 ? CarArt.Extra.Boards : CarArt.Extra.None),
                    new Vector3(x, 0.015f, DropZ + 3.6f), Quaternion.Euler(0, 180, 0));
                var b = co.AddComponent<BoxCollider>();
                b.center = new Vector3(x, 0.8f, DropZ + 3.6f);
                b.size = new Vector3(1.9f, 1.6f, CarArt.Length(style));
            }
            CartPort(root);
            CarParkGreens(root, front);
            info.van = new Vector3(-11.6f, 0, DropZ + 8f);
            info.vanYaw = 90;
            Van(root, info.van, info.vanYaw);
            // the keepers towed the water trailer to the plaza: from the car park no hose would reach the houses
            info.trailerParked = true;
            info.trailerSpot = new Vector3(17.35f, 0.03f, 8.4f);
            info.trailerSpotYaw = 0;
            var tr = root.Find("WaterTrailer");
            if (tr != null)
            {
                tr.localPosition = info.trailerSpot;
                tr.localRotation = Quaternion.Euler(0, info.trailerSpotYaw, 0);
            }
            Spawns(info, new Vector3(-2.6f, 0.08f, DropZ + 6.4f), 186);
            info.hasLoadZone = true;
            info.loadZone = new Vector3(-12.6f, 0.015f, DropZ + 3.6f);
            info.loadZoneYaw = 0;
            info.trashPos = new Vector3(-7.6f, 0, DropZ + 1f);
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), info.trashPos, 0, "TRASH", H("c8ffc8"));
            Station(root, IK.Trash, TrashBin(C("3a7a4a")), new Vector3(20.6f, 0.03f, 4.6f), -90, "TRASH", H("c8ffc8"));
            info.driveArea = Rect.MinMaxRect(-35f, DropZ + 0.6f, 35f, front + 8f);
            info.carts = 4;
            info.cartArea = Rect.MinMaxRect(-ZooX + 1.2f, ZooBack + 1.4f, ZooX - 1.2f, front - 0.6f);
        }

        /// <summary>The lawns beside the car park: trees, flower beds, a bench each, and a second row of parked cars by the
        /// street.</summary>
        static void CarParkGreens(Transform root, float front)
        {
            var r = new System.Random(4711);
            float mid = (DropZ + front) * 0.5f;
            foreach (var s in new[] { -1f, 1f })
            {
                foreach (var (x, z, k) in new[] { (39.4f, 3.6f, 1.2f), (44.6f, -4.2f, 1.45f), (48.2f, 5.0f, 1.0f), (53.0f, -1.2f, 1.5f),
                    (56.6f, 5.6f, 1.25f),
                    (57.2f, -5.8f, 1.1f) })
                {
                    var tr = NatureArt.Tree(NatureArt.Kind.Round, r, false, k) ?? Tree(r);
                    TreeObj(root, tr, new Vector3(s * x, 0, mid + z), (float)r.NextDouble() * 360f);
                }
                var fl = new MB();
                HouseArt.Flowers(fl, new Vector3(s * 47.5f, 0, front - 1.2f), 21f, 1.1f, r);
                HouseArt.Flowers(fl, new Vector3(s * 41.6f, 0, mid - 0.4f), 4.6f, 1.6f, r);
                EnvArt.Obj("LawnFlowers", fl, root, Vector3.zero, 0, false);
                EnvArt.Obj("Bench", HouseArt.Bench(C("8a5532")), root, new Vector3(s * 41.6f, 0, mid + 1.4f), 0);
            }
            var co = ZCols(root, "StreetCars");
            Color32[] cc = { C("f4f0e6"), C("e0703a"), C("7a5ac8") };
            float cz = front - 4.4f;
            for (int i = 0; i < 3; i++)
            {
                float x = new[] { 22.9f, 26.0f, 32.2f }[i];
                CarArt.Park(root, CarArt.Full(i, cc[i], i == 1 ? CarArt.Extra.Boards : CarArt.Extra.None), new Vector3(x, 0.015f, cz),
                    Quaternion.identity);
                var b = co.AddComponent<BoxCollider>();
                b.center = new Vector3(x, 0.8f, cz);
                b.size = new Vector3(1.9f, 1.6f, CarArt.Length(i));
            }
        }

        /// <summary>The roof the golf carts wait under.</summary>
        static void CartPort(Transform root)
        {
            var mb = new MB();
            float z0 = CartRow.z - 1.15f, z1 = CartRow.z + CartPitch * 3f + 1.15f, x0 = CartRow.x - 1.7f, x1 = CartRow.x + 2.0f,
                zm = (z0 + z1) * 0.5f;
            Color32 wood = C("8a6242"), green = C("3e8a4c");
            // four posts at the corners and one more at the back, close behind a charging post: whoever carries something to a cart
            // comes in from behind or between two carts
            const float Corner = 0.74f;
            var posts = new List<Vector3> { new Vector3(x0, 2.75f, z0), new Vector3(x0, 2.75f, z1), new Vector3(x1, 2.45f, z0),
                new Vector3(x1, 2.45f, z1),
                new Vector3(x1 + 0.08f, 2.45f, CartRow.z + CartPitch + Corner) };
            foreach (var p in posts) mb.Cylinder(new Vector3(p.x, 0, p.z), p.y, 0.07f, 0.07f, 9, wood);
            HouseArt.Beam(mb, new Vector3(x0 - 0.35f, 2.84f, zm), new Vector3(x1 + 0.35f, 2.46f, zm), z1 - z0 + 0.7f, 0.1f, green);
            for (int i = 0; i < 9; i++)
            {
                float z = z0 - 0.2f + i * (z1 - z0 + 0.4f) / 8f;
                HouseArt.Beam(mb, new Vector3(x0 - 0.35f, 2.92f, z), new Vector3(x1 + 0.35f, 2.54f, z), 0.12f, 0.05f, C("f0e8d0"));
            }
            mb.Box(new Vector3(x0 - 0.32f, 2.72f, zm), new Vector3(0.08f, 0.44f, z1 - z0 - 1.2f), C("f4ecd2"));
            // a charging post for each, at the corner of its cart
            for (int i = 0; i < 4; i++)
            {
                float z = CartRow.z + i * CartPitch + Corner;
                mb.RoundBox(new Vector3(x1 - 0.12f, 0.5f, z), new Vector3(0.2f, 1.0f, 0.3f), 0.05f, C("e8ecee"), 1);
                mb.Box(new Vector3(x1 - 0.225f, 0.78f, z), new Vector3(0.02f, 0.14f, 0.18f), G("8affa8"));
                mb.Box(new Vector3(CartRow.x + 0.2f, 0.018f, z - Corner + CartPitch * 0.5f), new Vector3(3.2f, 0.02f, 0.08f), C("f0f0e6"));
            }
            var go = EnvArt.Obj("CartPort", mb, root, Vector3.zero, 0, false);
            void Col(float x, float z, float h, float w)
            {
                var c = go.AddComponent<BoxCollider>();
                c.center = new Vector3(x, h * 0.5f, z);
                c.size = new Vector3(w, h, w);
            }
            foreach (var p in posts) Col(p.x, p.z, 2.6f, 0.16f);
            for (int i = 0; i < 4; i++) Col(x1 - 0.12f, CartRow.z + i * CartPitch + Corner, 1.0f, 0.28f);
            Label(go.transform, "GOLF CARTS", new Vector3(x0 - 0.37f, 2.72f, zm), -90, 0.5f, H("2e5a34"));
        }
    }
}

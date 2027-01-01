using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The building plan of the town: which house, shop or block of flats stands where. It is worked out before the
    /// ground is (from the streets and the big lots alone, with its own random numbers), because every building gets its own
    /// level ground (<see cref="Pad"/>) that the land then follows. Shops, flats and a few houses line the streets of the core, the
    /// suburbs have houses only; in a bend every house is turned to the street in front of its own door.</summary>
    public static partial class Locations
    {
        /// <summary>One building: town-space front centre at floor height, yaw (its front faces the street).</summary>
        public class Lot
        {
            public int kind;             // 0 shop, 1 flats, 2 house
            public int edge, side;       // the street it stands on, and which side of it
            public Vector3 at;
            public float yaw, w, d, h, front; // front: from its wall to the sidewalk
            public int floors, seed;
            public MB house;
            public float doorX, carX = float.NaN; // carX: the drive beside the house, if a car stands there
            public Bounds b;
            public Box2 foot, pad;
            /// <summary>The next one along the street, if it is a neighbour.</summary>
            public Lot next;
        }

        public static readonly List<Lot> Lots = new List<Lot>();
        const float LotSide = 0.45f, LotBack = 1.2f; // level ground beside and behind a building

        /// <summary>A square round a spot.</summary>
        static Box2 Around(float x, float z, float r) => new Box2(new Vector2(x, z), Vector2.up, r, r);

        /// <summary>Everything that is spoken for before any house gets built: the big lots, the job sites, the quay, the forest trail;
        /// and the pavement that has to stay clear of street furniture.</summary>
        static void SpokenFor(BoxMap used, BoxMap keep)
        {
            foreach (var e in Estates()) used.Add(e.r);
            used.Add(MM(64, 0, 96, 33));
            used.Add(QuayRect);
            // the Wildwood Trail leaves Hillcrest between two lots (no lot, tree, lamp or bin there)
            used.Add(MM(2f, 297f, 14f, 350f));
            keep.Add(MM(1f, 292f, 15f, 300f));
            // the sidewalk in front of driveways, car parks and store doors stays clear
            foreach (var w in WaysIn()) keep.Add(new Box2(w.at, Vector2.up, w.half + 1.5f, 2.6f));
            foreach (var r in new[] { MM(-14, 9.6f, 11, 14), MM(35, 10, 57, 14), Shift(MM(101, 10, 129, 14), GlassOff),
                Shift(MM(-68, 19, -44, 23), SparkyOff), MM(30, 19, 64, 23), Shift(MM(102, 19, 128, 23), GasOff), MM(-21, 19, 21, 23),
                MM(-24, 9.6f, -15, 11.6f) }) keep.Add(r);
            if (!TownJobs) return;
            foreach (int sl in SiteLocs())
            {
                used.Add(SiteLotTown(sl));
                var lr = SiteLotLocal(sl);
                keep.Add(XformRect(Rect.MinMaxRect(lr.xMin + 2f, lr.yMax - 0.5f, lr.xMax - 2f, lr.yMax + RoadNet.Walk + 0.4f),
                    v => SiteToTown(sl, v)));
            }
        }

        static Bounds BoundsOf(MB mb)
        {
            var b = new Bounds(mb.V[0], Vector3.zero);
            for (int i = 1; i < mb.V.Count; i++) b.Encapsulate(mb.V[i]);
            return b;
        }

        /// <summary>Is this whole box on the settled land, with room to the first hills and to the water?</summary>
        static bool OnLand(in Box2 b, float hills = 3f, float water = 12f)
        {
            for (int i = 0; i < 4; i++)
            {
                var p = ((Quad2)b)[i];
                if (hullD.At(p.x, p.y) > -hills || ShoreDist(p.x, p.y) < water || HillH(p.x, p.y) > 0.4f) return false;
            }
            return true;
        }

        /// <summary>Fills every street with buildings (called by Plan(), after the big lots and the first pass of the land).</summary>
        static void PlanLots(RoadNet net)
        {
            Lots.Clear();
            var rng = new System.Random(20417);
            float Rf() => (float)rng.NextDouble();
            var used = new BoxMap();
            SpokenFor(used, new BoxMap());
            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                var e = net.edges[ei];
                if (e.country) continue;
                bool core = Core(e);
                foreach (int side in new[] { 1, -1 })
                {
                    float s = 8f;
                    Lot next = null, prev = null;
                    MB home = null;
                    float homeDoor = 0, prevEnd = 0;
                    Bounds homeB = default;
                    while (s < e.len - 12f)
                    {
                        if (next == null)
                        {
                            float roll = Rf();
                            next = new Lot { kind = !core ? 2 : roll < 0.5f ? 0 : roll < 0.82f ? 1 : 2, edge = ei, side = side, seed = rng.Next() };
                            next.floors = next.kind == 0 ? 1 + rng.Next(3) : 3 + rng.Next(3);
                            next.w = next.kind == 0 ? 9f + rng.Next(5) : 12f + rng.Next(5);
                            next.d = next.kind == 0 ? 9f + rng.Next(4) : 10f + rng.Next(4);
                            home = HouseArt.NeighborHouse(new System.Random(next.seed), false, out homeDoor);
                            homeB = BoundsOf(home);
                        }
                        // what it wants to be, else a house (they are smaller)
                        var l = next;
                        bool placed = false;
                        float w = 0;
                        for (int go = l.kind == 2 ? 1 : 0; go < 2 && !placed; go++)
                        {
                            bool house = go == 1;
                            w = house ? homeB.size.x : l.w;
                            if (s + w > e.len - 6f) continue;
                            float d = house ? -homeB.min.z : l.d;
                            l.front = house ? 5.5f : l.kind == 0 ? 0.7f : 1.6f;
                            Vector3 a = RoadNet.At(e.pts, e.cum, s, out _), b = RoadNet.At(e.pts, e.cum, s + w, out _), u = b - a;
                            u.y = 0;
                            u.Normalize();
                            // away from the street; in a bend that comes nearer in the middle it moves back
                            var outN = new Vector3(u.z, 0, -u.x) * side;
                            float bulge = 0;
                            for (int k = 1; k < 6; k++)
                                bulge = Mathf.Max(bulge, Vector3.Dot(RoadNet.At(e.pts, e.cum, s + w * k / 6f, out _) - a, outN));
                            var front = (a + b) * 0.5f + outN * (RoadNet.Clear + bulge);
                            l.yaw = YawOf(-outN);
                            var right = Quaternion.Euler(0, l.yaw, 0) * Vector3.right;
                            // (a house's mesh isn't centred on its front door's axis, but its walls are)
                            float x0 = house ? homeB.min.x : -w * 0.5f, x1 = house ? homeB.max.x : w * 0.5f;
                            l.at = front + outN * l.front - right * (x0 + x1) * 0.5f;
                            l.at.y = RoadNet.At(e.pts, e.cum, s + w * 0.5f, out _).y;
                            l.foot = Box2.Of(l.at, l.yaw, x0, x1, -d, l.front);
                            if (used.Hits(l.foot, 0.3f) || !OnLand(l.foot) || InMountain(front.x, front.z) || !OffStreet(l.foot)) continue;
                            bool free = true;
                            foreach (var o in Lots)
                                if (o.foot.Hits(l.foot, !house && o.kind != 2 ? 0.9f : 2.4f)) { free = false; break; }
                            if (!free) continue;
                            placed = true;
                            l.w = w;
                            l.d = d;
                            if (house)
                            {
                                l.kind = 2;
                                l.house = home;
                                l.doorX = homeDoor;
                                l.b = homeB;
                                l.h = homeB.max.y;
                                l.floors = 1;
                            }
                            else l.h = 3.4f + 2.9f * (l.floors - 1);
                            l.pad = Box2.Of(l.at, l.yaw, x0 - LotSide, x1 + LotSide, -d - LotBack, l.front - 0.3f);
                        }
                        if (!placed) { s += 1.5f; continue; }
                        Lots.Add(l);
                        if (prev != null && s - prevEnd < 14f) prev.next = l;
                        prev = l;
                        prevEnd = s + w;
                        next = null;
                        s += w + (l.kind != 2 ? 0.95f + Rf() * 1.4f : 3f + Rf() * 2.5f);
                    }
                }
            }
        }

        /// <summary>Bushes along the walls of a house and in the corners of its garden.</summary>
        static void HouseBushes(Lot l, Quaternion q, System.Random r)
        {
            float Rf() => (float)r.NextDouble();
            void At(float x, float z, float size)
            {
                var p = G3(l.at + q * new Vector3(x, 0, z), -0.05f);
                NatureArt.Bush(Plot(p), r, p, size);
            }
            for (float x = l.b.min.x + 0.5f; x < l.b.max.x - 0.3f; x += 1.0f + Rf() * 0.9f)
                if (Mathf.Abs(x - l.doorX) > 1.5f && Rf() < 0.7f) At(x, l.b.max.z + 0.5f, 0.55f + Rf() * 0.2f);
            foreach (float k in new[] { -1f, 1f })
                for (float z = l.b.min.z; z < l.b.max.z - 1f; z += 1.6f + Rf() * 2f)
                    if (Rf() < 0.45f) At(k > 0 ? l.b.max.x + 0.55f : l.b.min.x - 0.55f, z, 0.6f + Rf() * 0.35f);
            for (int i = 0, n = 2 + r.Next(4); i < n; i++)
                At(Mathf.Lerp(l.b.min.x - 0.6f, l.b.max.x + 0.6f, Rf()), l.b.min.z - 0.9f - Rf() * Mathf.Max(0.2f, LotBack - 1.4f), 0.7f
                    + Rf() * 0.5f);
        }

        // ------------------------------------------------------------------ building them
        static System.Collections.IEnumerator Buildings(Transform root, System.Random rng)
        {
            int nameAt = rng.Next(ShopNames.Length), named = 0;
            Color32 pave = C("c9c5bd"), paveD = C("a9a59d");
            foreach (var l in Lots)
            {
                var r = new System.Random(l.seed ^ 0x51f3);
                float Rf() => (float)r.NextDouble();
                var q = Quaternion.Euler(0, l.yaw, 0);
                var at = l.at;
                taken.Add(l.foot);
                yield return null;
                if (l.kind == 2)
                {
                    Put(l.house, at, l.yaw);
                    Solid(at + q * l.b.center, l.b.size, l.yaw);
                    // path to the sidewalk, a mailbox, on a level street often a car in the drive (the fences: Gardens.cs)
                    var door = at + q * new Vector3(l.doorX, 0, 0);
                    float walk = l.front - 0.2f, yd = LandH((door + q * new Vector3(0, 0, walk)).x, (door + q * new Vector3(0, 0, walk)).z);
                    if (Mathf.Abs(yd - at.y) < 0.25f)
                        for (float z = 1.1f; z < walk; z += 0.62f)
                        {
                            var pp = G3(door + q * new Vector3(0, 0, z), 0.01f);
                            var pm = Chunk(pp);
                            pm.Push(pp, Lay(pp.x, pp.z, l.yaw, 0.3f, 0.5f));
                            pm.Box(Vector3.zero, new Vector3(1.0f, 0.05f, 0.5f), Mats.Shade(C("d2cab8"), 0.92f + Rf() * 0.1f));
                            pm.Pop();
                        }
                    else GardenSteps(door, q, l.yaw, 0.8f, walk);
                    var edge = door + q * new Vector3(0, 0, l.front - 0.4f);
                    Put(HouseArt.Mailbox(TownArt.CarColors[r.Next(TownArt.CarColors.Length)]),
                        G3(edge + q * new Vector3(1.05f, 0, 0), -0.03f), l.yaw);
                    HouseBushes(l, q, new System.Random(r.Next()));
                    if (r.NextDouble() < 0.6 && Mathf.Abs(l.doorX + (l.doorX > 0 ? -4.2f : 4.2f)) + 1.2f < l.pad.hx)
                    {
                        l.carX = l.doorX + (l.doorX > 0 ? -4.2f : 4.2f);
                        // two strips for the wheels
                        for (float z = 0.9f; z < l.front - 0.3f; z += 0.9f)
                            foreach (var k in new[] { -0.75f, 0.75f })
                            {
                                var pp = G3(at + q * new Vector3(l.carX + k, 0, z + 0.2f), 0.004f);
                                var pm = Chunk(pp);
                                pm.Push(pp, Lay(pp.x, pp.z, l.yaw, 0.4f, 0.3f));
                                pm.Box(Vector3.zero, new Vector3(0.62f, 0.05f, 0.86f), Mats.Shade(C("bcb8b0"), 0.95f + Rf() * 0.08f));
                                pm.Pop();
                            }
                        ParkedCar(G3(at + q * new Vector3(l.carX, 0, 2.9f)), l.yaw + (r.NextDouble() < 0.5 ? 0 : 180), r);
                    }
                    else l.carX = float.NaN;
                    continue;
                }
                bool shop = l.kind == 0;
                string name = null;
                string wall = FlatWalls[r.Next(FlatWalls.Length)], awn = "3a8ae0";
                if (shop && named < ShopNames.Length)
                {
                    var sn = ShopNames[(nameAt + named++) % ShopNames.Length];
                    name = sn.name;
                    wall = sn.wall;
                    awn = sn.awn;
                }
                var mb = new MB();
                float signY = TownArt.Storefront(mb, r, l.w, l.d, l.floors, C(wall), C("fbf8f2"), shop ? C(awn) : new Color32(0, 0, 0, 0),
                    shop, r.NextDouble() < 0.4);
                // paved right up to the front
                mb.Box(new Vector3(0, -0.13f, l.front * 0.5f), new Vector3(l.w, 0.33f, l.front), pave);
                for (float x = -l.w * 0.5f + 1.6f; x < l.w * 0.5f - 0.2f; x += 1.6f)
                    mb.Box(new Vector3(x, 0.036f, l.front * 0.5f), new Vector3(0.025f, 0.004f, l.front), paveD);
                Put(mb, at, l.yaw);
                Solid(at + q * new Vector3(0, 2.5f, -l.d * 0.5f), new Vector3(l.w, 5f, l.d), l.yaw);
                if (name != null)
                    SignBoard(root, name, at + q * new Vector3(0, signY + 0.3f, 0.32f), l.yaw,
                        new Vector2(Mathf.Min(l.w - 1.2f, name.Length * 0.34f + 1.0f), 0.75f), C("2a2c34"), C(awn), H("fff4dc"), 0.34f);
                if (shop)
                {
                    Put(HouseArt.Planter(r, C("5a6a78")), at + q * new Vector3(-l.w * 0.28f, 0.03f, 1.0f));
                    if (r.NextDouble() < 0.5)
                    {
                        var bp = at + q * new Vector3(-0.02f * l.w, 0.03f, 1.05f);
                        Put(HouseArt.Bench(C("b08050")), bp, l.yaw);
                        Solid(bp + Vector3.up * 0.4f, new Vector3(1.7f, 0.8f, 0.6f), l.yaw);
                    }
                }
            }
        }

        /// <summary>Steps from the sidewalk to a front door on another level (they follow the garden's slope).</summary>
        static void GardenSteps(Vector3 door, Quaternion q, float yaw, float z0, float z1)
        {
            Color32 stone = C("c8beac");
            const float D = 0.44f;
            int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / D));
            float d = (z1 - z0) / n;
            for (int i = 0; i < n; i++)
            {
                var a = door + q * new Vector3(0, 0, z0 + d * i);
                var b = door + q * new Vector3(0, 0, z0 + d * (i + 1));
                var m = (a + b) * 0.5f;
                m.y = Mathf.Max(LandH(a.x, a.z), LandH(b.x, b.z)) + 0.02f;
                var mb = Chunk(m);
                mb.Push(m, Quaternion.Euler(0, yaw, 0));
                mb.Box(new Vector3(0, -0.15f, 0), new Vector3(1.3f, 0.3f, d + 0.01f), Mats.Shade(stone, i % 2 == 0 ? 1f : 0.93f));
                mb.Pop();
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The building plan of the town: which house, shop or block of flats stands where. It is worked out before the
    /// ground is (from the streets and the big lots alone, with its own random numbers), because every building gets its own
    /// level terrace (<see cref="Pad"/>) that the ground then follows. Shops and flats only stand where their street is
    /// level; along the climbing streets the houses step up the slope one by one, each at the height of the street in
    /// front of its door, with a planted stone wall between two gardens.</summary>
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
            public bool slope;           // its street climbs past it
            public MB house;
            public float doorX, carX = float.NaN; // carX: the drive beside the house, if a car stands there
            public Bounds b;
            public Rect foot, pad;
        }

        /// <summary>A planted retaining wall in the gap between two terraces of different height: the gap in the frame of the
        /// house (x0..x1 along the street, z from its back to the sidewalk).</summary>
        struct StepWall { public Vector3 at; public float yaw, x0, x1, z0, z1; }

        public static readonly List<Lot> Lots = new List<Lot>();
        static readonly List<StepWall> stepWalls = new List<StepWall>();
        static int bigPads;                       // the first pads are the big lots (the ground mesh follows their edges)
        const float LotGap = 1.5f;                // the strip between two terraces of different height
        const float LotSide = 1.5f, LotBack = 2f; // level ground beside and behind a building

        /// <summary>Everything that is spoken for before any house gets built: roads, the shop, the stores, the park, the job
        /// sites, stairways and the forest trail; and the pavement that has to stay clear of street furniture. Returns how many of the
        /// rects are lots (the roads come last).</summary>
        static int SpokenFor(RoadNet net, List<Rect> used, List<Rect> keep)
        {
            // lots that are spoken for: our shop, the three stores, the park, Mega Mart, the gas station, the roundabout
            used.AddRange(new[] { MM(-16, -13.5f, 16, 12.6f), MM(31, -15, 61, 12.6f), Shift(GlassLot, GlassOff),
                Shift(SparkyLot, SparkyOff),
                MM(-19, 19, 19, 50), MM(28, 23, 66, 62), Shift(GasLot, GasOff), MM(64, 0, 96, 33), MartGate });
            // the sidewalk in front of driveways, car parks and store doors stays clear
            keep.AddRange(new[] { MM(-14, 10, 11, 14), MM(35, 10, 57, 14), Shift(MM(101, 10, 129, 14), GlassOff),
                Shift(MM(-68, 19, -44, 23), SparkyOff),
                MM(30, 19, 64, 23), Shift(MM(102, 19, 128, 23), GasOff), MM(-21, 19, 21, 23), MM(-24, 9.6f, -15, 11.6f) });
            // the Wildwood Trail leaves Hillcrest between two houses (no lot, tree, lamp or bin there)
            used.Add(MM(-1f, UpZ + RoadNet.Half, 12f, HillZ0 + 4f));
            keep.Add(MM(-2f, UpZ, 13f, UpZ + RoadNet.Clear + 2.5f));
            // so do the public stairways
            foreach (var st in StairTab)
            {
                if (!TownJobs && st.y < SouthZ - 20f) continue;
                used.Add(MM(st.x - 2f, st.y - 0.5f, st.x + 2f, st.z + 0.5f));
                foreach (var ez in new[] { st.y, st.z }) keep.Add(MM(st.x - 1.8f, ez - 2.5f, st.x + 1.8f, ez + 2.5f));
            }
            // the job lots are spoken for, and the pavement in front of their driveways stays clear
            foreach (var l in SiteLots()) used.Add(Rect.MinMaxRect(l.xMin - 0.5f, l.yMin - 0.5f, l.xMax + 0.5f, l.yMax + 0.5f));
            if (TownJobs)
                foreach (int sl in SiteLocs())
                {
                    var lr = SiteLotLocal(sl);
                    keep.Add(XformRect(Rect.MinMaxRect(lr.xMin + 2f, lr.yMax - 0.5f, lr.xMax - 2f, lr.yMax + RoadNet.Walk + 0.4f),
                        v => SiteToTown(sl, v)));
                }
            int lots = used.Count;
            // nothing gets built on the roads
            foreach (var e in net.edges)
                for (int i = 0; i < e.flat.Length - 1; i++)
                {
                    var a = e.flat[i];
                    var b = e.flat[i + 1];
                    float m = RoadNet.Clear + 0.1f;
                    used.Add(MM(Mathf.Min(a.x, b.x) - m, Mathf.Min(a.z, b.z) - m, Mathf.Max(a.x, b.x) + m, Mathf.Max(a.z, b.z) + m));
                }
            return lots;
        }

        static float RectGap(Rect a, Rect b)
        {
            float dx = Mathf.Max(0f, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax)),
                dz = Mathf.Max(0f, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static Bounds BoundsOf(MB mb)
        {
            var b = new Bounds(mb.V[0], Vector3.zero);
            for (int i = 1; i < mb.V.Count; i++) b.Encapsulate(mb.V[i]);
            return b;
        }

        /// <summary>Fills every street with buildings (called by Plan(), after the big lots and the first pass of the slope).</summary>
        static void PlanLots(RoadNet net)
        {
            Lots.Clear();
            stepWalls.Clear();
            var rng = new System.Random(20417);
            var used = new List<Rect>();
            SpokenFor(net, used, new List<Rect>());
            var town = MM(HillX0 + 2f, TownJobs ? CoastZ + 6f : -76f, HillX1 - 2f, HillZ0 - 1f);
            bool IsFree(Rect r)
            {
                foreach (var t in used) if (t.Overlaps(r)) return false;
                return true;
            }

            // may this terrace lie here? Not over another one at a different height, and no cliff to anything near it
            const float Steep = 0.9f, WallMax = 3.4f;
            bool Fits(Rect pad, float h, int edge, int side)
            {
                foreach (var p in pads)
                {
                    float gap = RectGap(p.r, pad), dh = Mathf.Abs(p.h - h);
                    if (gap > 18f || dh < 0.06f) continue;
                    if (gap < LotGap - 0.02f) return false;
                    if (dh > Steep * gap) return false;
                }
                foreach (var l in Lots)
                {
                    float gap = RectGap(l.pad, pad), dh = Mathf.Abs(l.at.y - h);
                    if (gap > 18f || dh < 0.06f) continue;
                    if (gap < LotGap - 0.02f) return false;
                    bool neighbour = l.edge == edge && l.side == side; // a planted wall holds the step between two gardens
                    if (dh > (neighbour ? Mathf.Max(WallMax, Steep * gap) : Steep * gap)) return false;
                }
                for (int i = 0; i < net.edges.Count; i++)
                {
                    if (i == edge) continue;
                    for (int k = 0; k <= 4; k++)
                        for (int m = 0; m <= 4; m++)
                        {
                            if (k > 0 && k < 4 && m > 0 && m < 4) continue;
                            float x = Mathf.Lerp(pad.xMin, pad.xMax, k / 4f), z = Mathf.Lerp(pad.yMin, pad.yMax, m / 4f);
                            float d = RoadNear(net.edges[i], x, z, 22f, out var y);
                            if (d > 1e6f) continue;
                            if (Mathf.Abs(y - h) > Steep * Mathf.Max(0f, d - RoadFlat) + 0.12f) return false;
                        }
                }
                return true;
            }

            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                var e = net.edges[ei];
                for (int si = 0; si < e.flat.Length - 1; si++)
                {
                    var a = e.flat[si];
                    var b = e.flat[si + 1];
                    a.y = b.y = 0;
                    float len = (b - a).magnitude;
                    if (len < 14f) continue;
                    var dir = (b - a) / len;
                    var right = new Vector3(dir.z, 0, -dir.x);
                    float StreetY(float s)
                    {
                        var p = a + dir * Mathf.Clamp(s, 0f, len);
                        RoadNear(e, p.x, p.z, 30f, out var y);
                        return y;
                    }
                    foreach (int side in new[] { 1, -1 })
                    {
                        var outN = right * side;
                        float yaw = YawOf(-outN);
                        var q = Quaternion.Euler(0, yaw, 0);
                        float s = 1f + (float)rng.NextDouble() * 3f;
                        Lot next = null;
                        Lot prev = null;
                        MB home = null;
                        float homeDoor = 0;
                        Bounds homeB = default;
                        while (s < len - 8f)
                        {
                            if (next == null)
                            {
                                double roll = rng.NextDouble();
                                next = new Lot { kind = roll < 0.55 ? 0
                                    : roll < 0.8 ? 1
                                    : 2, edge = ei, side = side, yaw = yaw, seed = rng.Next() };
                                next.floors = next.kind == 0 ? 1 + rng.Next(3) : 3 + rng.Next(2);
                                next.w = next.kind == 0 ? 9f + rng.Next(5) : 12f + rng.Next(4);
                                next.d = next.kind == 0 ? 9f + rng.Next(3) : 10f + rng.Next(3);
                                home = HouseArt.NeighborHouse(new System.Random(next.seed), false, out homeDoor);
                                homeB = BoundsOf(home);
                            }
                            // what it wants to be, else a house (they are smaller, and the only ones that stand on a slope)
                            var l = next;
                            bool placed = false, room = false;
                            float w = 0, x0 = 0, x1 = 0, z0 = 0;
                            for (int go = l.kind == 2 ? 1 : 0; go < 2 && !placed; go++)
                            {
                                bool house = go == 1;
                                w = house ? homeB.size.x : l.w;
                                if (s + w > len - 2f) continue;
                                room = true;
                                float lo = float.MaxValue, hi = float.MinValue;
                                for (int k = 0; k <= 6; k++)
                                {
                                    float y = StreetY(s + w * k / 6f);
                                    lo = Mathf.Min(lo, y);
                                    hi = Mathf.Max(hi, y);
                                }
                                bool level = hi - lo < (house ? 0.3f : 0.55f);
                                if (!house && !level) continue;
                                l.front = house ? (level ? 5.5f : 6.2f) : l.kind == 0 ? 0.7f : 1.6f;
                                l.at = a + dir * (s + w * 0.5f) + outN * (RoadNet.Clear + l.front);
                                // (a house's mesh isn't centred on its front door's axis, but its walls are)
                                x0 = house ? homeB.min.x : -w * 0.5f;
                                x1 = house ? homeB.max.x : w * 0.5f;
                                z0 = house ? homeB.min.z : -l.d;
                                l.foot = RectOf(l.at, yaw, x0, x1, z0, l.front - 0.3f);
                                l.pad = RectOf(l.at, yaw, x0 - LotSide, x1 + LotSide, z0 - LotBack, level ? l.front - 0.3f : 2f);
                                l.at.y = StreetY(s + w * 0.5f);
                                if (!IsFree(l.foot) || !town.Contains(l.foot.min) || !town.Contains(l.foot.max)
                                    || !Fits(l.pad, l.at.y, ei, side))
                                    continue;
                                placed = true;
                                l.slope = !level;
                                l.w = w;
                                if (house)
                                {
                                    l.kind = 2;
                                    l.house = home;
                                    l.doorX = homeDoor;
                                    l.b = homeB;
                                    l.d = -homeB.min.z;
                                    l.h = homeB.max.y;
                                    l.floors = 1;
                                }
                                else l.h = 3.4f + 2.9f * (l.floors - 1);
                            }
                            if (!room) break;
                            if (!placed) { s += 1.5f; continue; }
                            used.Add(l.foot);
                            Lots.Add(l);
                            // a step down or up from the last garden: a planted wall in the gap
                            if (prev != null && Mathf.Abs(prev.at.y - l.at.y) > 0.3f && RectGap(prev.pad, l.pad) < 3.2f)
                            {
                                // the gap as seen from this house (its own x axis may run against the street's)
                                float xs = Mathf.Sign(Vector3.Dot(q * Vector3.right, dir)), g = RectGap(prev.pad, l.pad);
                                float e0 = xs > 0 ? x0 - LotSide - g
                                    : x1 + LotSide, zb = Mathf.Max(z0, prev.house != null ? prev.b.min.z : -prev.d) - LotBack;
                                stepWalls.Add(new StepWall { at = l.at, yaw = yaw, x0 = e0, x1 = e0 + g, z0 = zb, z1 = l.front - 0.25f });
                            }
                            prev = l;
                            next = null;
                            // the next one: gardens on a slope are a wall apart
                            s += w + (l.slope ? 2f * LotSide + LotGap + 0.02f
                                : l.kind == 2 ? 1.5f + (float)rng.NextDouble() * 3f
                                : 0.4f + (float)rng.NextDouble() * 2.5f);
                        }
                    }
                }
            }
            foreach (var l in Lots) pads.Add(new Pad { r = l.pad, h = l.at.y });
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
                lotRects.Add(l.foot);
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
                    if (!l.slope && r.NextDouble() < 0.6 && Mathf.Abs(l.doorX) + 4.2f < l.w * 0.5f + 1f)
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
            foreach (var sw in stepWalls) BuildStepWall(root, sw, rng);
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

        /// <summary>The stone planter between two gardens at different heights: as wide as the gap, as high as the upper
        /// garden, stepping down to the street with it, a hedge on top.</summary>
        static void BuildStepWall(Transform root, StepWall sw, System.Random rng)
        {
            Color32 stone = C("a59a88"), cap = C("c8beac"), leaf = C("4a8a3a");
            var q = Quaternion.Euler(0, sw.yaw, 0);
            float w = sw.x1 - sw.x0, xm = (sw.x0 + sw.x1) * 0.5f;
            const float Seg = 1.6f;
            int n = Mathf.Max(1, Mathf.RoundToInt((sw.z1 - sw.z0) / Seg));
            float d = (sw.z1 - sw.z0) / n;
            for (int i = 0; i < n; i++)
            {
                float zm = sw.z0 + d * (i + 0.5f), lo = float.MaxValue, hi = float.MinValue;
                foreach (var x in new[] { sw.x0 - 0.05f, sw.x1 + 0.05f })
                    foreach (var z in new[] { zm - d * 0.5f, zm + d * 0.5f })
                    {
                        var g = sw.at + q * new Vector3(x, 0, z);
                        float y = LandH(g.x, g.z);
                        lo = Mathf.Min(lo, y);
                        hi = Mathf.Max(hi, y);
                    }
                if (hi - lo < 0.3f) continue;
                var c = sw.at + q * new Vector3(xm, 0, zm);
                float top = hi + 0.16f, bot = lo - 0.5f;
                c.y = 0;
                var mb = Chunk(c);
                mb.Push(c, q);
                mb.Box(new Vector3(0, (top + bot) * 0.5f, 0), new Vector3(w, top - bot, d + 0.01f),
                    Mats.Shade(stone, 0.94f + 0.1f * Hash01((int)(c.x * 3), (int)(c.z * 3), 7)));
                foreach (var sx in new[] { -1f, 1f })
                {
                    mb.Box(new Vector3(sx * (w * 0.5f - 0.1f), top + 0.03f, 0), new Vector3(0.3f, 0.1f, d + 0.01f), cap);
                    // courses of stone on the sides
                    for (float y = lo + 0.1f; y < top - 0.2f; y += 0.36f)
                        for (int k = 0; k < 2; k++)
                            mb.Box(new Vector3(sx * (w * 0.5f + 0.005f), y + 0.14f,
                                (k - 0.5f) * d * 0.5f + (Hash01((int)(y * 9), i, k) - 0.5f) * 0.12f), new Vector3(0.03f, 0.27f, d * 0.44f),
                                Mats.Shade(stone, 0.8f + 0.32f * Hash01((int)(c.x * 7) + k, (int)(c.z * 7) + (int)(y * 5), 5)));
                }
                mb.Pop();
                // (the hedge on it closes the plot like a fence)
                Solid(new Vector3(c.x, (top + bot) * 0.5f + 0.35f, c.z), new Vector3(w, top - bot + 0.7f, d), sw.yaw);
                c.y = top - 0.05f;
                EnvArt.Obj("Hedge", HouseArt.Hedge(d + 0.02f, 0.75f, w - 0.55f, rng, leaf), root, c, sw.yaw + 90f, false, HouseArt.HedgeMat);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town around the shop (location 0), spread over a mountainside (heights: Relief.cs): Main Street past the
    /// shop on the middle terrace, avenues that climb north to North Street and on to Hillcrest and drop south to South
    /// Street, Harbour Road and the coast, traffic lights, a roundabout and sweeping corners; neighbours and shops line
    /// every street, public stairways cut between the terraces. Three stores you can walk or drive to: Reef &amp; Ripple (fish and decor),
    /// Sparky's Spares (equipment, spare parts, repairs) and Glass Act (tanks, custom-built to order). Built deterministically on every
    /// peer.</summary>
    public static partial class Locations
    {
        public const float StreetZ = 16.5f, StreetHalf = RoadNet.Half, LaneOff = RoadNet.LaneOff;
        /// <summary>The grid: avenue x positions, South Street, North Street and Hillcrest (the top one), the roundabout on Main
        /// Street.</summary>
        public const float AveW = -124f, Ave1 = -30f, Ave2 = 25f, Ave3 = 80f, AveE = 188f, SouthZ = -46f, NorthZ = 86f, UpZ = 134f,
            RoundR = 11f;
        // stores that stand on their own terrace: their lot as drawn, and where it was moved to
        static readonly Rect SparkyLot = MM(-71, 20, -41, 46), GlassLot = MM(97, -19, 133, 12.6f), GasLot = MM(101, 21, 129, 47);
        static readonly Vector3 SparkyOff = new Vector3(-30f, HWest, 0), GlassOff = new Vector3(31f, HEast, 0),
            GasOff = new Vector3(31f, HEast, 0);

        /// <summary>How far North Street bends away behind the park.</summary>
        static float Bend(float x)
        {
            float u = Mathf.Clamp01((Ave2 - x) / (Ave2 - Ave1)), s = Mathf.Sin(Mathf.PI * u);
            return 8f * s * s;
        }

        /// <summary>Public stairways between the terraces: x, from z, to z.</summary>
        static readonly Vector3[] StairTab = { new Vector3(0f, 50f, NorthZ + Bend(0f) - RoadNet.Clear),
            new Vector3(-9.5f, NorthZ + Bend(-9.5f) + RoadNet.Clear, UpZ - RoadNet.Clear),
            new Vector3(130f, NorthZ + RoadNet.Clear, UpZ - RoadNet.Clear),
            new Vector3(23.5f, HarbourZ + RoadNet.Clear, SouthZ - RoadNet.Clear),
            new Vector3(-12f, CoastZ + RoadNet.Clear, HarbourZ - RoadNet.Clear) };
        public const int StoreFish = 0, StoreElectro = 1, StoreGlass = 2, StoreScales = 3;

        static Dictionary<int, MB> townChunks;
        static Transform townSolids;
        static List<Rect> taken;      // footprints of lots, roads and anything big (no building or tree goes there)
        static List<Rect> keepFree;   // driveways and store fronts (no lamps, bins or trees on the sidewalk there)
        static readonly Color32 White = new Color32(255, 255, 255, 255);

        static MB Chunk(Vector3 p)
        {
            int key = Mathf.FloorToInt((p.x + 480f) / 48f) * 1000 + Mathf.FloorToInt((p.z + 480f) / 48f);
            if (!townChunks.TryGetValue(key, out var mb)) { mb = new MB(); townChunks[key] = mb; }
            return mb;
        }

        /// <summary>Added to everything Put / Solid place: the lot being built stands on its own terrace.</summary>
        static Vector3 lotOff;

        /// <summary>Builds one lot (written round its original spot) on its own terrace: moves what it builds under the
        /// transform it gets, what it Puts, and the spots it adds to the location's info.</summary>
        static void OnTerrace(Transform root, LocInfo info, Vector3 off, System.Action<Transform> build)
        {
            var t = new GameObject("Terrace").transform;
            t.SetParent(root, false);
            t.localPosition = off;
            int s0 = info.storeSlots.Count, k0 = info.keepers.Count;
            lotOff = off;
            try { build(t); } finally { lotOff = Vector3.zero; }
            for (int i = s0; i < info.storeSlots.Count; i++) info.storeSlots[i].pos += off;
            for (int i = k0; i < info.keepers.Count; i++) info.keepers[i].pos += off;
        }

        /// <summary>Adds a piece of town decor to the merged mesh of its 48 m cell.</summary>
        static void Put(MB src, Vector3 pos, float yaw = 0) => Chunk(pos + lotOff).Add(src, pos + lotOff, yaw);

        static void Put(MB src, Vector3 pos, Quaternion rot)
        {
            var mb = Chunk(pos);
            mb.Push(pos, rot);
            mb.Add(src, Vector3.zero, 0);
            mb.Pop();
        }

        /// <summary>A static box collider (players, props and the van bump into it).</summary>
        static void Solid(Vector3 c, Vector3 size, float yaw = 0)
        {
            var go = new GameObject("Solid");
            go.transform.SetParent(townSolids, false);
            go.transform.localPosition = c + lotOff;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.AddComponent<BoxCollider>().size = size;
        }

        static void Wall(Transform root, Vector3 c, Vector3 size)
        {
            var go = new GameObject("TownEdge");
            go.transform.SetParent(root, false);
            go.transform.localPosition = c;
            go.layer = Layers.PlayerBlock;
            go.AddComponent<BoxCollider>().size = size;
        }

        static void StoreLamp(Transform root, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("StoreLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        static void SignBoard(Transform root, string text, Vector3 pos, float yaw, Vector2 size, Color32 bg, Color32 edge, Color textC,
            float textSize, bool glow = false)
        {
            var mb = new MB();
            mb.RoundBox(Vector3.zero, new Vector3(size.x, size.y, 0.1f), 0.04f, bg, 1);
            mb.Box(new Vector3(0, 0, -0.015f), new Vector3(size.x + 0.1f, size.y + 0.1f, 0.08f), edge);
            var go = EnvArt.Obj("Sign", mb, root, pos, yaw, false);
            FitSign(Label(go.transform, text, new Vector3(0, 0, 0.056f), 0, textSize, textC, glow), size.x * 0.92f, textSize);
        }

        static Rect MM(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(x0, z0, x1, z1);

        /// <summary>A parked car: one from the vehicle pack where it's imported, else a procedural one. Takes the same
        /// random numbers either way (style, then colour), so the town is laid out the same for every peer.</summary>
        static void ParkedCar(Vector3 pos, float yaw, System.Random rng)
        {
            int st = rng.Next(4), col = rng.Next(TownArt.CarColors.Length);
            var cm = PackArt.Choose(st, col, out var paint);
            // its wheels on the slope
            var lie = Lay(pos.x + lotOff.x, pos.z + lotOff.z, yaw);
            if (cm != null)
            {
                Put(PackArt.Mb(PackArt.Painted(cm, cm.full, paint)), pos + lotOff, lie);
                float h = Mathf.Min(cm.hgt, 2.4f);
                Solid(pos + Vector3.up * h * 0.5f, new Vector3(cm.wid, h, cm.len), yaw);
                return;
            }
            var car = new MB();
            TownArt.Car(car, TownArt.CarColors[col], st);
            Put(car, pos + lotOff, lie);
            Solid(pos + Vector3.up * 0.75f, new Vector3(1.8f, 1.5f, TownArt.CarLength(st)), yaw);
        }

        static bool Free(Rect r)
        {
            foreach (var t in taken) if (t.Overlaps(r)) return false;
            return true;
        }

        static bool Clear(Vector3 p)
        {
            foreach (var t in keepFree) if (t.Contains(new Vector2(p.x, p.z))) return false;
            return true;
        }

        static Vector3 V(float x, float z) => new Vector3(x, 0, z);
        static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        // ================================================================== the town
        /// <summary>In small steps (TownKeep.cs runs them: over many frames behind the title screen, or all at once).</summary>
        static System.Collections.IEnumerator BuildTown(Transform root, LocInfo info, System.Random rng)
        {
            info.town = true;
            townChunks = new Dictionary<int, MB>();
            taken = new List<Rect>();
            keepFree = new List<Rect>();
            Plan();
            yield return null;
            LandMats();
            yield return null;
            LandPrep();
            lotOff = Vector3.zero;
            LoadProf.Mark("land");
            townSolids = new GameObject("TownSolids").transform;
            townSolids.SetParent(root, false);
            yield return null;
            Color grassA = H("6fc05a"), grassB = H("58a848");
            // the job sites' lots (Harbour Heights, south of the ring road): their own lawns fill the holes
            var lots = SiteLots();
            yield return TownGround(root, lots);
            LoadProf.Mark("ground");
            info.driveArea = Rect.MinMaxRect(HillX0 + 3f, TownJobs ? CoastZ - 4.5f : -75f, HillX1 - 3f, HillZ0 - 1f);
            // invisible town limits (behind the tree line, across the forest hill in the north; the sea wall closes the
            // south). Tall, so they hold on the hill too.
            float zs = TownJobs ? CoastZ - 8f : -78f, zm = (zs + HillZ1) * 0.5f, zl = HillZ1 - zs, xm = (HillX0 + HillX1) * 0.5f,
                xl = HillX1 - HillX0;
            Wall(root, new Vector3(HillX0, 40, zm), new Vector3(1, 200, zl));
            Wall(root, new Vector3(HillX1, 40, zm), new Vector3(1, 200, zl));
            if (!TownJobs) Wall(root, new Vector3(xm, 40, -78), new Vector3(xl, 200, 1));
            Wall(root, new Vector3(xm, 40, HillZ1), new Vector3(xl, 200, 1));
            int nl = SpokenFor(Plan(), taken, keepFree);
            // (the lots, not the roads)
            lotRects.Clear();
            lotRects.AddRange(taken.GetRange(0, nl));
            var net = info.roads = Plan();
            Streets(root, info, net, rng);
            yield return null;
            StreetCollider(root, net);
            LoadProf.Mark("streets");
            yield return null;
            if (TownJobs)
            {
                var shore = new GameObject("Shore").transform;
                shore.SetParent(root, false);
                shore.localPosition = new Vector3(0, HCoast, 0);
                Coast(shore, new System.Random(rng.Next()));
            }
            ShopLot(root, rng);
            LoadProf.Mark("coast+lot");
            Park(root, rng);
            LoadProf.Mark("park");
            yield return null;
            yield return FishStore(root, info, rng);
            LoadProf.Mark("fishstore");
            yield return null;
            yield return ScalesStore(root, info, rng);
            LoadProf.Mark("scales");
            yield return null;
            OnTerrace(root, info, SparkyOff, t => ElectroStore(t, info, rng));
            info.repairDesk += SparkyOff;
            yield return null;
            OnTerrace(root, info, GlassOff, t => GlassStore(t, info, rng));
            info.glassPreview += GlassOff;
            info.tankCounter += GlassOff;
            info.buildBay += GlassOff;
            info.glassBay += GlassOff;
            LoadProf.Mark("sparky+glass");
            yield return null;
            MegaMart(root, rng);
            LoadProf.Mark("mart");
            OnTerrace(root, info, GasOff, t => GasStation(t, rng));
            LoadProf.Mark("gas");
            yield return null;
            yield return Buildings(root, new System.Random(rng.Next()));
            LoadProf.Mark("buildings");
            yield return null;
            StreetFurniture(root, net, rng);
            LoadProf.Mark("furniture");
            foreach (var st in StairTab) if (TownJobs || st.y > SouthZ - 20f) Stairway(st.x, st.y, st.z);
            StreetEdges(net);
            LoadProf.Mark("edges");
            yield return null;
            yield return Forest(root, rng);
            LoadProf.Mark("forest");

            foreach (var kv in townChunks)
                if (kv.Value.VertCount > 0)
                {
                    foreach (var c in kv.Value.Cells(48f)) EnvArt.Obj("Town" + kv.Key, c, root, Vector3.zero, 0, false);
                    yield return null;
                }
            townChunks = null;
            LoadProf.Mark("chunks");
            // the job sites on their lots (the live one, at a job, is built by the job itself)
            if (TownJobs) foreach (int sl in SiteLocs())
                if (sl != activeSite)
                {
                    BuildScenerySite(root, sl);
                    LoadProf.Mark("site" + sl);
                    yield return null;
                }

            // grass on the lawns (pack clumps, or unlit procedural tufts like the job yards)
            Color32 tb = Mats.Shade((Color32)grassB, 1.05f), tt = Mats.Shade((Color32)grassA, 1.38f);
            Tufts(root, "ParkTufts", rng, Rect.MinMaxRect(-16f, 23f, 16f, 47f), 700, tb, tt,
                (x, z) => Mathf.Abs(x) > 1.4f && Mathf.Abs(z - 34f) > 1.4f && new Vector2(x, z - 34f).magnitude > 4.2f
                    && !(x < -5.5f && x > -12.5f && z > 39f) && !(Mathf.Abs(z - 34f) < 1.6f));
            Tufts(root, "ShopTufts", rng, Rect.MinMaxRect(-14f, 5.6f, 12f, 11f), 300, tb, tt,
                (x, z) => Mathf.Abs(x) > 0.9f && !(x < -2f && z < 11.2f && z > 7.8f));
            LoadProf.Mark("tufts");
        }

        // ------------------------------------------------------------------ the street network
        static void Arc(List<Vector3> l, Vector3 c, float r, float a0, float a1, float step = 6f)
        {
            int k = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / step));
            for (int i = 0; i <= k; i++)
            {
                float a = Mathf.Lerp(a0, a1, (float)i / k) * Mathf.Deg2Rad;
                l.Add(c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r);
            }
        }

        static RoadNet BuildNet()
        {
            var n = new RoadNet();
            float Z = StreetZ;
            Vector3 Y(float x, float z, float h) => new Vector3(x, h, z);
            int mW = n.AddNode(Y(AveW, Z, HWest)), m1 = n.AddNode(Y(Ave1, Z, 0), true), m2 = n.AddNode(Y(Ave2, Z, 0), true);
            int m3 = n.AddNode(Y(Ave3, Z, 0), false, RoundR), mE = n.AddNode(Y(AveE, Z, HEast));
            int s1 = n.AddNode(Y(Ave1, SouthZ, HSouth), TownJobs), s2 = n.AddNode(Y(Ave2, SouthZ, HSouth)),
                s3 = n.AddNode(Y(Ave3, SouthZ, HSouth), TownJobs);
            int n1 = n.AddNode(Y(Ave1, NorthZ, HNorth)), n2 = n.AddNode(Y(Ave2, NorthZ, HNorth)),
                n3 = n.AddNode(Y(Ave3, NorthZ, HNorth + 0.5f));
            int nW = n.AddNode(Y(AveW, NorthZ, HNorthW)), nE = n.AddNode(Y(AveE, NorthZ, HNorthE));
            var grades = new Dictionary<int, float[]>(); // where a road climbs or falls between its junctions
            // Main Street: up to Sparky's in the west and Glass Act in the east
            grades[n.AddEdge(mW, m1, null, 8.5f)] = new[] { 57f, HWest, 80f, 0f };
            n.AddEdge(m1, m2, null, 8f);
            n.AddEdge(m2, m3, null, 8.5f);
            grades[n.AddEdge(m3, mE, null, 9.5f)] = new[] { 43f, HEast };
            // the avenues
            n.AddEdge(m1, s1, null, 8f);
            n.AddEdge(m1, n1, null, 8f);
            n.AddEdge(m2, s2, null, 8f);
            n.AddEdge(m2, n2, null, 8f);
            n.AddEdge(m3, s3, null, 8.5f);
            n.AddEdge(m3, n3, null, 8.5f);
            // the ring road: sweeping corners, a bend behind the park and an S-bend in the east. South Street is level in
            // front of the job sites.
            const float R = 20f;
            var sw = new List<Vector3> { V(AveW, SouthZ + R) };
            Arc(sw, V(AveW + R, SouthZ + R), R, 180f, 270f);
            grades[n.AddEdge(mW, s1, sw, 10f)] = new[] { -54f, HSouth };
            n.AddEdge(s1, s2, null, 10f);
            n.AddEdge(s2, s3, null, 10f);
            var se = new List<Vector3> { V(AveE - R, SouthZ) };
            Arc(se, V(AveE - R, SouthZ + R), R, -90f, 0f);
            for (float z = SouthZ + R + 2.5f; z < Z - 1f; z += 2.5f)
            {
                float u = (z - (SouthZ + R)) / (Z - (SouthZ + R));
                se.Add(V(AveE + 7f * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * u), z));
            }
            grades[n.AddEdge(s3, mE, se, 9f)] = new[] { 53f, HSouth };
            n.AddEdge(mE, nE, null, 9f);
            n.AddEdge(mW, nW, null, 9f);
            n.AddEdge(nE, n3, null, 9.5f);
            n.AddEdge(n3, n2, null, 10f);
            var bump = new List<Vector3>();
            for (float x = Ave2 - 2.5f; x > Ave1 + 1f; x -= 2.5f) bump.Add(V(x, NorthZ + Bend(x)));
            n.AddEdge(n2, n1, bump, 8f);
            n.AddEdge(n1, nW, null, 9.5f);
            // Hillcrest: up the mountain from both ends of North Street, two plateaus with the villas in between
            var hc = new List<Vector3> { V(AveW, UpZ - R) };
            Arc(hc, V(AveW + R, UpZ - R), R, 180f, 90f);
            Arc(hc, V(AveE - R, UpZ - R), R, 90f, 0f);
            grades[n.AddEdge(nW, nE, hc, 9f)] = new[] { 60f, HHillW, 147f, HHillW, 187f, HHillE, 282f, HHillE };
            if (TownJobs)
            {
                // Harbour Heights: two avenues down to Harbour Road, which loops round to Coast Road by the sea
                int hA = n.AddNode(Y(Ave1, HarbourZ, HHarbour)), hB = n.AddNode(Y(Ave3, HarbourZ, HHarbour));
                int cA = n.AddNode(Y(Ave1, CoastZ, HCoast)), cB = n.AddNode(Y(Ave3, CoastZ, HCoast));
                n.AddEdge(s1, hA, null, 9f);
                n.AddEdge(s3, hB, null, 9f);
                n.AddEdge(hA, hB, null, 9f);
                n.AddEdge(cA, cB, null, 9.5f);
                var wl = new List<Vector3>();
                Arc(wl, V(DistW + R, HarbourZ - R), R, 90f, 180f);
                Arc(wl, V(DistW + R, CoastZ + R), R, 180f, 270f);
                grades[n.AddEdge(hA, cA, wl, 10f)] = new[] { 62f, HHarbour, -86f, HCoast };
                var el = new List<Vector3>();
                Arc(el, V(DistE - R, HarbourZ - R), R, 90f, 0f);
                Arc(el, V(DistE - R, CoastZ + R), R, 0f, -90f);
                grades[n.AddEdge(hB, cB, el, 10f)] = new[] { 58f, HHarbour, -96f, HCoast };
            }
            for (int i = 0; i < n.edges.Count; i++) n.Grade(i, grades.TryGetValue(i, out var g) ? g : new float[0]);
            return n;
        }

        // ------------------------------------------------------------------ roads, kerbs, markings
        /// <summary>A strip along a polyline between two side offsets (right of travel = +), with an optional kerb face.</summary>
        static void Ribbon(MB mb, List<Vector3> pts, float o0, float o1, float y, Color32 c, float face = 0f)
        {
            int start = mb.VertCount;
            for (int i = 0; i < pts.Count; i++)
            {
                var sd = RoadNet.Side(pts, i);
                mb.Vert(pts[i] + sd * o0 + Vector3.up * y, Vector3.up, Vector2.zero, c);
                mb.Vert(pts[i] + sd * o1 + Vector3.up * y, Vector3.up, Vector2.zero, c);
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = start + i * 2, b = a + 1, cc = a + 3, d = a + 2;
                if (o1 > o0) mb.Quad(a, d, cc, b); else mb.Quad(a, b, cc, d);
            }
            if (face <= 0f) return;
            // the vertical face at o0 (a kerb facing the road)
            int fs = mb.VertCount;
            for (int i = 0; i < pts.Count; i++)
            {
                var sd = RoadNet.Side(pts, i);
                var n = -sd.normalized * Mathf.Sign(o1 - o0);
                mb.Vert(pts[i] + sd * o0 + Vector3.up * (y - face), n, Vector2.zero, Mats.Shade(c, 0.82f));
                mb.Vert(pts[i] + sd * o0 + Vector3.up * y, n, Vector2.zero, Mats.Shade(c, 0.82f));
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = fs + i * 2, b = a + 1, cc = a + 3, d = a + 2;
                if (o1 > o0) mb.Quad(a, d, cc, b); else mb.Quad(a, b, cc, d);
            }
        }

        /// <summary>The outer edge of a sidewalk: a low wall down into the ground beside it.</summary>
        static void Skirt(MB mb, List<Vector3> pts, float o, float y, float depth, Color32 c)
        {
            int start = mb.VertCount;
            for (int i = 0; i < pts.Count; i++)
            {
                var sd = RoadNet.Side(pts, i) * o;
                var n = sd.normalized;
                mb.Vert(pts[i] + sd + Vector3.up * y, n, Vector2.zero, c);
                mb.Vert(pts[i] + sd + Vector3.up * (y - depth), n, Vector2.zero, c);
            }
            for (int i = 0; i < pts.Count - 1; i++)
            {
                int a = start + i * 2, b = a + 1, cc = a + 3, d = a + 2;
                if (o > 0) mb.Quad(a, d, cc, b); else mb.Quad(a, b, cc, d);
            }
        }

        /// <summary>Dashes along a polyline (centre lines, give-way lines).</summary>
        static void Dashes(MB mb, List<Vector3> pts, float off, float dash, float gap, float w, Color32 c)
        {
            var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
            float len = cum[pts.Count - 1];
            for (float s = gap * 0.5f; s + dash < len; s += dash + gap)
            {
                var a = RoadNet.At(pts, cum, s, out var d);
                var b = RoadNet.At(pts, cum, s + dash, out _);
                var sd = new Vector3(d.z, 0, -d.x).normalized;
                var m = (a + b) * 0.5f + sd * off;
                mb.Push(m + Vector3.up * 0.004f, Quaternion.LookRotation((b - a).sqrMagnitude > 1e-4f ? b - a : d));
                mb.Box(Vector3.zero, new Vector3(w, 0.008f, (b - a).magnitude), c);
                mb.Pop();
            }
        }

        static void Streets(Transform root, LocInfo info, RoadNet net, System.Random rng)
        {
            var mb = new MB();
            Color32 asphalt = C("5a5a64"), line = C("f0f0e0"), conc = C("c9c5bd"), joint = C("a9a59d"), curb = C("dedad2"),
                yellow = C("f2c43a");
            const float Hf = RoadNet.Half, Wk = RoadNet.Walk;
            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                var e = net.edges[ei];
                float c0 = net.DrawClear(e.a), c1 = net.DrawClear(e.b);
                var mid = RoadNet.Sub(e.pts, e.cum, c0, e.len - c1);
                Ribbon(mb, mid, -Hf, Hf, 0f, asphalt);
                Ribbon(mb, mid, Hf - 0.32f, Hf - 0.22f, 0.003f, line);
                Ribbon(mb, mid, -Hf + 0.22f, -Hf + 0.32f, 0.003f, line);
                Dashes(mb, mid, 0f, 2f, 2f, 0.14f, line);
                // kerbs and sidewalks on both sides
                foreach (var sg in new[] { 1f, -1f })
                {
                    Ribbon(mb, mid, sg * Hf, sg * (Hf + 0.14f), 0.07f, curb, 0.075f);
                    Ribbon(mb, mid, sg * (Hf + 0.14f), sg * (Hf + Wk), 0.035f, conc);
                    Skirt(mb, mid, sg * (Hf + Wk), 0.035f, 0.32f, Mats.Shade(conc, 0.85f));
                }
                // paving joints across the sidewalks
                var cum = new float[mid.Count];
                for (int i = 1; i < mid.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(mid[i - 1], mid[i]);
                for (float s = 0.8f; s < cum[mid.Count - 1]; s += 1.6f)
                {
                    var p = RoadNet.At(mid, cum, s, out var d);
                    var sd = new Vector3(d.z, 0, -d.x).normalized;
                    foreach (var sg in new[] { 1f, -1f })
                    {
                        mb.Push(p + sd * sg * (Hf + 0.14f + (Wk - 0.14f) * 0.5f) + Vector3.up * 0.037f, Quaternion.LookRotation(d));
                        mb.Box(Vector3.zero, new Vector3(Wk - 0.14f, 0.004f, 0.025f), joint);
                        mb.Pop();
                    }
                }
            }
            // junctions
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                if (net.nodes[ni].edges.Count < 3) continue;
                Junction(mb, net, ni);
                if (net.nodes[ni].round > 0) Roundabout(mb, net, ni, rng);
            }
            // car parks: fish store front, Mega Mart, Glass Act yard, Sparky's
            mb.Box(new Vector3(46f, 0.004f, 7.9f), new Vector3(19f, 0.02f, 6.4f), C("6a6a72"));
            TownArt.ParkingBays(mb, 37.5f, 54.4f, 10.4f, 4.8f);
            mb.Box(new Vector3(39.8f, 0.004f, 34.0f), new Vector3(19.6f, 0.02f, 21f), C("6a6a72")); // (Scales & Tails stands on the corner)
            mb.Box(new Vector3(56.8f, 0.004f, 41.45f), new Vector3(14.4f, 0.02f, 6.1f), C("6a6a72"));
            mb.Box(new Vector3(56.8f, 0.004f, 23.95f), new Vector3(14.4f, 0.02f, 0.9f), C("b8b4ac"));
            for (int row = 0; row < 2; row++)
                for (float x = 31.5f; x <= 49f; x += 2.7f)
                    mb.Box(new Vector3(x, 0.016f, row == 0 ? 29.0f : 37.6f), new Vector3(0.1f, 0.01f, 4.8f), line);
            mb.Box(new Vector3(115f, 0.004f, 8.0f) + GlassOff, new Vector3(24f, 0.02f, 6.2f), C("8a8a90"));
            for (float x = 104f; x < 127f; x += 1.2f)
                mb.Box(new Vector3(x, 0.016f, 5.2f) + GlassOff, new Vector3(0.6f, 0.01f, 0.25f), yellow);
            mb.Box(new Vector3(-56f, 0.004f, 24.4f) + SparkyOff, new Vector3(20f, 0.02f, 4.6f), C("6a6a72"));
            for (float x = -65f; x <= -47f; x += 2.7f)
                mb.Box(new Vector3(x, 0.016f, 24.4f) + SparkyOff, new Vector3(0.1f, 0.01f, 4.4f), line);
            // our driveway (van + trailer) out to the sidewalk
            float vx = info.van.x, vz = info.van.z, z0 = StreetZ - StreetHalf;
            mb.Box(new Vector3(vx - 2.4f, 0.004f, vz), new Vector3(10.2f, 0.03f, 3.0f), C("b8b4ac"));
            mb.Box(new Vector3(vx + 2.2f, 0.004f, (vz + 1.5f + z0 - 1.8f) * 0.5f), new Vector3(7.2f, 0.03f, z0 - 1.8f - vz - 1.5f),
                C("b8b4ac"));
            for (float x = vx - 7.3f; x < vx + 2.6f; x += 2.0f) mb.Box(new Vector3(x, 0.02f, vz), new Vector3(0.025f, 0.004f, 3.0f), joint);
            foreach (var c in mb.Cells(48f)) EnvArt.Obj("Streets", c, root, Vector3.zero, 0, false);

            // walkers stroll the inner half of every straight stretch of sidewalk, and through the park
            foreach (var e in net.edges)
            {
                for (int i = 0; i < e.flat.Length - 1; i++)
                {
                    var a = e.flat[i];
                    var b = e.flat[i + 1];
                    a.y = b.y = 0;
                    if ((b - a).magnitude < 24f) continue;
                    var d = (b - a).normalized;
                    var sd = new Vector3(d.z, 0, -d.x);
                    if (i == 0) a += d * (net.DrawClear(e.a) + 0.5f);
                    if (i == e.flat.Length - 2) b -= d * (net.DrawClear(e.b) + 0.5f);
                    foreach (var sg in new[] { 1f, -1f })
                    {
                        var p = a + sd * sg * (RoadNet.Half + 1.2f);
                        var q = b + sd * sg * (RoadNet.Half + 1.2f);
                        info.walkLanes.Add(new Vector4(p.x, p.z, q.x, q.z));
                    }
                }
            }
            info.walkLanes.Add(new Vector4(0.6f, 23.5f, 0.6f, 46f));
            info.walkLanes.Add(new Vector4(-15f, 34.6f, 15f, 34.6f));
            // and up and down the public stairways
            foreach (var st in StairTab) if (TownJobs || st.y > SouthZ - 20f) info.walkLanes.Add(new Vector4(st.x, st.y, st.x, st.z));
        }

        static void Roundabout(MB mb, RoadNet net, int ni, System.Random rng)
        {
            var n = net.nodes[ni];
            var c = n.p;
            Color32 line = C("f0f0e0"), curb = C("dedad2");
            mb.Torus(c + new Vector3(0, 0.002f, 0), 5.35f, 0.05f, 56, 3, line);
            mb.Cylinder(c, 0.14f, 4.9f, 4.9f, 40, curb);
            mb.Cylinder(c + new Vector3(0, 0.14f, 0), 0.06f, 4.75f, 4.75f, 40, C("5fb84a"));
            TownArt.FishStatue(mb, c + new Vector3(0, 0.2f, 0), 1.6f, C("ff8a3a"));
            TownArt.Flowers(mb, c + new Vector3(0, 0.1f, 3.2f), new Vector2(3.2f, 0.9f), rng);
            TownArt.Flowers(mb, c + new Vector3(0, 0.1f, -3.2f), new Vector2(3.2f, 0.9f), rng);
            Solid(c + new Vector3(0, 1.5f, 0), new Vector3(6.6f, 3f, 6.6f));
        }

        // ------------------------------------------------------------------ our own lot
        static void ShopLot(Transform root, System.Random rng)
        {
            var mb = new MB();
            Color32 pave = C("d2cab8");
            float front = 5.16f, walk0 = StreetZ - StreetHalf - 1.8f;
            for (float z = front + 0.7f; z < walk0 - 0.25f; z += 0.62f)
                for (int k = -1; k <= 1; k += 2)
                {
                    mb.Push(new Vector3(k * 0.31f + ((float)rng.NextDouble() - 0.5f) * 0.06f, 0.008f, z),
                        Quaternion.Euler(0, ((float)rng.NextDouble() - 0.5f) * 8f, 0));
                    mb.Box(Vector3.zero, new Vector3(0.56f, 0.04f, 0.52f), Mats.Shade(pave, 0.9f + (float)rng.NextDouble() * 0.15f));
                    mb.Pop();
                }
            Put(mb, Vector3.zero);
            foreach (var (x0, x1) in new[] { (-6.75f, -1.75f), (1.75f, 6.75f) })
                EnvArt.Obj("Hedge", HouseArt.Hedge(x1 - x0, 0.5f, 0.55f, rng, C("3a7a3a")), root,
                    new Vector3((x0 + x1) * 0.5f, 0, front + 0.42f), 0, false, HouseArt.HedgeMat);
            foreach (var k in new[] { -1.35f, 1.35f })
                EnvArt.Obj("Planter", HouseArt.Planter(rng, C("5a6a78")), root, new Vector3(k, 0, front + 0.8f), 0, false);
            EnvArt.Obj("Bench", HouseArt.Bench(C("b08050")), root, new Vector3(4.4f, 0, front + 1.75f), 180);
            Put(HouseArt.Mailbox(C("2a4a8a")), new Vector3(7.4f, 0, walk0 - 0.4f));
            // a sign by the street pointing at the shop
            // (its name comes with the save game)
            SignBoard(root, "OUR SHOP", new Vector3(9.6f, 1.6f, walk0 - 0.3f), 0, new Vector2(2.6f, 0.7f), C("2f8fb0"), C("ffd040"),
                H("fff8e0"), 0.32f);
            keepSign = root.GetChild(root.childCount - 1).GetComponentInChildren<TMPro.TextMeshPro>(true);
            var post = new MB();
            foreach (var x in new[] { -1.1f, 1.1f }) post.Box(new Vector3(x, 0.65f, 0), new Vector3(0.1f, 1.3f, 0.1f), C("5a5e66"));
            Put(post, new Vector3(9.6f, 0, walk0 - 0.35f));
            Solid(new Vector3(9.6f, 1f, walk0 - 0.32f), new Vector3(2.7f, 2f, 0.2f));
        }

        // ------------------------------------------------------------------ Guppy Park (across from the shop)
        static void Park(Transform root, System.Random rng)
        {
            var mb = new MB();
            Color32 gravel = C("e0d4b8");
            float zA = StreetZ + StreetHalf + 1.8f;
            mb.Box(new Vector3(0, 0.006f, (zA + 47f) * 0.5f), new Vector3(2.6f, 0.03f, 47f - zA), gravel);
            mb.Box(new Vector3(0, 0.006f, 34f), new Vector3(32f, 0.03f, 2.6f), gravel);
            mb.Cylinder(new Vector3(0, 0.0f, 34f), 0.035f, 5.2f, 5.2f, 40, gravel);
            TownArt.Fountain(mb, new Vector3(0, 0, 34f));
            Solid(new Vector3(0, 0.6f, 34f), new Vector3(6.4f, 1.2f, 6.4f));
            Solid(new Vector3(0, 2.2f, 34f), new Vector3(1.0f, 4f, 1.0f));
            TownArt.Playground(mb, new Vector3(-8.5f, 0, 42f), 0);
            Solid(new Vector3(-11.5f, 1.2f, 41.6f), new Vector3(1.6f, 2.4f, 1.6f));
            TownArt.Flowers(mb, new Vector3(-7f, 0, 28f), new Vector2(5f, 1.4f), rng);
            TownArt.Flowers(mb, new Vector3(7f, 0, 28f), new Vector2(5f, 1.4f), rng);
            TownArt.Flowers(mb, new Vector3(9f, 0, 40f), new Vector2(3f, 3f), rng);
            Put(mb, Vector3.zero);
            // benches facing the fountain
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Sin(a) * 6.6f, 0, 34f + Mathf.Cos(a) * 6.6f);
                float yaw = i * 60f + 30f + 180f;
                Put(HouseArt.Bench(C("b08050")), p, yaw);
                Solid(p + Vector3.up * 0.4f, new Vector3(1.7f, 0.8f, 0.6f), yaw);
            }
            // a low hedge along the sidewalk with an opening for the path
            foreach (var (x0, x1) in new[] { (-15.5f, -1.8f), (1.8f, 15.5f) })
                EnvArt.Obj("Hedge", HouseArt.Hedge(x1 - x0, 0.6f, 0.6f, rng, C("4a8a3a")), root,
                    new Vector3((x0 + x1) * 0.5f, 0, zA + 0.5f), 0, false, HouseArt.HedgeMat);
            SignBoard(root, "GUPPY PARK", new Vector3(-3.6f, 1.5f, zA + 1.3f), 180, new Vector2(2.4f, 0.6f), C("3a7a3a"), C("f4e8c8"),
                H("fff8e0"), 0.3f);
            // trees around the edge of the park
            for (int i = 0; i < 16; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (12.5f + (float)rng.NextDouble() * 2.5f), z = zA + 3f + (i / 2) * 3.0f;
                if (z > 47f) break;
                var p = new Vector3(x, 0, z);
                Put(i % 3 == 0 ? Maple(rng) : Tree(rng), p, (float)rng.NextDouble() * 360f);
                Solid(p + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
            }
            // a weeping willow and an umbrella tree on the lawns (nature pack only; their own Random)
            var willow = PackArt.Get("Tree_22_Spring");
            var umbrella = PackArt.Get("Tree_05_Spring");
            if (willow != null && umbrella != null)
            {
                Put(PackArt.Mb(willow, 0.8f), V(6.8f, 46.2f), 200f);
                Solid(V(6.8f, 46.2f) + Vector3.up, new Vector3(0.6f, 2f, 0.6f));
                Put(PackArt.Mb(umbrella, 0.75f), V(-7.5f, 25.2f), 40f);
                Solid(V(-7.5f, 25.2f) + Vector3.up, new Vector3(0.4f, 2f, 0.4f));
            }
        }

        // ------------------------------------------------------------------ shared store helpers
        /// <summary>One thing for sale on a shelf: its model, a buy collider (IK.StoreItem) and a price tag.</summary>
        static void ShopItem(Transform root, LocInfo info, int store, int item, Vector3 pos, float yaw, Vector3 room, float front = -1f)
        {
            var d = ItemDB.Get(item);
            if (d == null) return;
            int idx = info.storeSlots.Count;
            var slot = new StoreSlot { store = store, item = item, pos = pos, yaw = yaw };
            info.storeSlots.Add(slot);
            var go = new GameObject("StoreItem" + idx);
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.layer = Layers.Interact;
            Mesh mesh;
            Bounds b;
            if (d.model != PM.None)
            {
                mesh = PropArt.Get(d.model);
                b = mesh.bounds;
            }
            else
            {
                // tools have no model of their own: a product box in the store's colours
                var bm = new MB();
                Color32 bc0 = d.cat == ItemCat.Tool ? C("2f6ab0") : C("b08850"), band = d.tool == ToolId.Washer ? C("ffd040") : C("ff8a3a");
                TownArt.ProductBox(bm, new Vector3(0.42f, 0.32f, 0.22f), bc0, band);
                mesh = bm.ToMesh("productbox");
                b = mesh.bounds;
            }
            float s = Mathf.Min(1.6f, room.x / Mathf.Max(0.01f, b.size.x), room.y / Mathf.Max(0.01f, b.size.y),
                room.z / Mathf.Max(0.01f, b.size.z));
            var vis = Mats.MakeObj("Vis", mesh, PropArt.Mat(d.model, true), go.transform);
            vis.layer = Layers.Interact;
            vis.transform.localScale = Vector3.one * s;
            vis.transform.localPosition = new Vector3(-b.center.x * s, -b.min.y * s + 0.005f, -b.center.z * s);
            var col = go.AddComponent<BoxCollider>();
            col.size = Vector3.Max(new Vector3(b.size.x * s, b.size.y * s, b.size.z * s), new Vector3(0.22f, 0.16f, 0.2f));
            col.center = new Vector3(0, col.size.y * 0.5f, 0);
            var it = go.AddComponent<Interact>();
            it.kind = IK.StoreItem;
            it.id = idx;
            // price tag on the shelf edge below the item
            // (on a shelf the card clips onto the front lip; on a plinth it stands just in front of the item)
            float ty = front > 0 ? -0.04f : -0.035f;
            if (front <= 0) front = room.z * 0.5f + 0.02f;
            slot.card = PriceCard.Make(go.transform, new Vector3(0, ty, front), Mathf.Clamp(room.x * 0.8f, 0.17f, 0.24f), 0.092f);
        }

        /// <summary>A display tank with live fish of one species (local visuals) you can buy from (IK.StoreFish).</summary>
        static void FishTank(Transform root, LocInfo info, FishSpecies sp, TankSpec spec, Vector3 pos, float yaw, int count,
            bool feature = false, Biome biome = Biome.Desert, int props = 0, ScapeDef scape = null)
        {
            if (scape != null) spec = scape.Spec(spec);
            int idx = info.storeSlots.Count;
            var slot = new StoreSlot { store = sp.critter != null ? StoreScales : StoreFish, fish = sp.id, pos = pos, yaw = yaw };
            info.storeSlots.Add(slot);
            var tv = TankView.Build(root, spec, pos, yaw, 600 + info.storeTanks.Count);
            info.storeTanks.Add(tv.transform);
            if (spec.viv > 0) VivDisplay(tv, new System.Random(spec.seed), scape);
            else if (sp.critter != null) TerraDisplay(tv, biome, new System.Random(spec.seed), sp, count, props, scape);
            else
            {
                tv.SetWater(0.95f, 0f, spec.water);
                var lt = tv.gameObject.AddComponent<LocalTank>();
                lt.tank = tv;
                if (scape != null)
                {
                    lt.AddScape(scape);
                    if (!scape.open) lt.AddGear(EquipType.Light, PM.LightBar);
                    tv.SetLed(true, Color.white, 1f);
                }
                lt.AddFish(sp, count);
            }
            var it = tv.gameObject.AddComponent<Interact>();
            it.kind = IK.StoreFish;
            it.id = idx;
            // a price card on the stand
            float y = Mathf.Max(0.25f, spec.standHeight * 0.55f), z = spec.size.z * 0.5f + 0.09f;
            var card = new MB();
            card.RoundBox(Vector3.zero, new Vector3(0.62f, 0.26f, 0.012f), 0.02f, feature ? C("ffe9a8") : C("fffaf0"), 1);
            EnvArt.Obj("Card", card, tv.transform, new Vector3(0, y, z - 0.01f), 0, false);
            slot.tag = Label(tv.transform, "", new Vector3(0, y, z), 0, 0.085f, H("16303e"));
            slot.tag.rectTransform.sizeDelta = new Vector2(0.58f, 0.25f);
            slot.tag.enableAutoSizing = true;
            slot.tag.fontSizeMin = 0.4f;
            slot.tag.fontSizeMax = 0.92f;
        }

        static TankSpec Spec(Vector3 size, int frame, int stand, float sh, int sub, int bg, Water w, System.Random r)
            => new TankSpec { size = size, frame = frame, stand = stand, standHeight = sh, substrate = sub, background = bg, water = w,
                seed = r.Next() };

        static RoomStyle StoreStyle(string wallA, string wallB, int pattern, string floorA, string floorB, int floorType, string trim,
            ExtStyle ext)
            => new RoomStyle { wallA = H(wallA), wallB = H(wallB), wallPattern = pattern, floorA = H(floorA), floorB = H(floorB),
                floorType = floorType, height = 3.6f, trim = H(trim), ext = ext };

        /// <summary>The fish species a town store keeps in its display tanks (deterministic per seed).</summary>
        static List<FishSpecies> StoreFishList(System.Random r, Water water, int n, int maxRarity)
        {
            var pool = new List<FishSpecies>();
            foreach (var s in FishDB.All)
                if (s.cat == FishCat.Normal && s.water == water && (int)s.rarity <= maxRarity && s.rarity != Rarity.Legendary)
                    pool.Add(s);
            pool.Sort((a, b) => a.rarity != b.rarity ? a.rarity.CompareTo(b.rarity) : a.id.CompareTo(b.id));
            var res = new List<FishSpecies>();
            // a spread from cheap to fancy
            for (int i = 0; i < n && pool.Count > 0; i++)
            {
                int k = Mathf.Clamp(Mathf.FloorToInt((i + (float)r.NextDouble() * 0.9f) / n * pool.Count), 0, pool.Count - 1);
                res.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return res;
        }

        // ------------------------------------------------------------------ Reef & Ripple: fish, decor, plants, gravel
        static System.Collections.IEnumerator FishStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = 36f, X1 = 56f, Z0 = -10f, Z1 = 4f, CX = 46f;
            var ext = new ExtStyle { wall = 2, wallC = H("e8f6f4"), trim = H("1a8a9a"), roof = 1, awning = H("1a8a9a"), canopy = true,
                door = H("1a8a9a"), plinth = H("6a7a80") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1),
                StoreStyle("bfe8f0", "a8dce8", 3, "e8f4f4", "c8e0e4", 1, "1a8a9a", ext),
                new List<Vector4> { new Vector4(0, 0, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(0, -6f, 4f, 1.8f), new Vector4(0, 6f, 4f, 1.8f) });
            SignBoard(root, "REEF & RIPPLE", new Vector3(CX, 3.55f, Z1 + 0.25f), 0, new Vector2(6.4f, 1.0f), C("1a8a9a"), C("ffd040"),
                H("fffbe8"), 0.62f);
            SignBoard(root, "fish · decor · plants", new Vector3(CX, 2.85f, Z1 + 0.24f), 0, new Vector2(3.2f, 0.36f), C("fffbe8"),
                C("1a8a9a"), H("1a6a7a"), 0.2f);
            var lights = H("eaf8ff");
            StoreLamp(root, new Vector3(41f, 3.1f, -3f), lights, 10f, 1.0f);
            StoreLamp(root, new Vector3(51f, 3.1f, -3f), lights, 10f, 1.0f);
            StoreLamp(root, new Vector3(46f, 3.1f, -8f), H("bfe8ff"), 9f, 0.8f);
            for (int i = 0; i < 4; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f8f8")), root, new Vector3(39.5f + i * 4.6f, 3.6f, -3f), 0, false);

            var r = new System.Random(rng.Next());
            // freshwater wall: 6 tanks along the back
            var fresh = StoreFishList(r, Water.Fresh, 6, 2);
            for (int i = 0; i < fresh.Count; i++)
            {
                // every display tank shows off another floor and backdrop you can buy here
                int[] fs = { FloorArt.Moss, FloorArt.Cobbles, FloorArt.Litter, FloorArt.Black, FloorArt.Grass, FloorArt.Slate },
                    bs = { BackArt.Roots, BackArt.Slate, BackArt.Branches, BackArt.Midnight, BackArt.Bamboo, BackArt.Plants };
                r.Next(6);
                var spec = Spec(new Vector3(1.2f, 0.55f, 0.45f), i % 2 == 0 ? 0 : 6, 2, 0.8f, fs[i % 6], bs[i % 6], Water.Fresh, r);
                // (two of them are finished aquascapes)
                FishTank(root, info, fresh[i], spec, new Vector3(38.6f + i * 3.0f, 0, Z0 + 0.62f), 0, 4 + r.Next(4),
                    scape: i == 1 ? Scapes.All[1]
                        : i == 4 ? Scapes.All[2]
                        : null);
                yield return null;
            }
            Label(root, "FRESHWATER", new Vector3(CX, 2.75f, Z0 + 0.12f), 0, 0.36f, H("1a6a7a"));
            // saltwater wall on the right, under a blue light
            LoadProf.Mark("fresh");
            var salt = StoreFishList(r, Water.Salt, 3, 2);
            for (int i = 0; i < salt.Count; i++)
            {
                var spec = Spec(new Vector3(1.4f, 0.6f, 0.5f), 5, 2, 0.75f, i == 0 ? FloorArt.Coral
                    : i == 1 ? FloorArt.Seagrass
                    : FloorArt.White, i == 0 ? BackArt.Reef : i == 1 ? BackArt.Kelp : BackArt.Midnight, Water.Salt, r);
                FishTank(root, info, salt[i], spec, new Vector3(X1 - 0.65f, 0, -6.8f + i * 3.0f), -90, 3 + r.Next(3));
                yield return null;
            }
            Label(root, "SALTWATER", new Vector3(X1 - 0.12f, 2.75f, -3.8f), -90, 0.36f, H("2a5aa0"));
            StoreLamp(root, new Vector3(X1 - 1.5f, 2.6f, -3.8f), H("7ab8ff"), 7f, 1.0f);
            // the fish of the week: something rare on a gold stand in the middle of the floor
            var rare = StoreFishList(r, r.NextDouble() < 0.5 ? Water.Fresh : Water.Salt, 1, 3);
            if (rare.Count > 0 && rare[0].rarity < Rarity.Rare)
            {
                foreach (var s in FishDB.All) if (s.cat == FishCat.Normal && s.rarity == Rarity.Rare && s.water != Water.Brackish)
                {
                    rare[0] = s;
                    if (r.NextDouble() < 0.3) break;
                }
            }
            if (rare.Count > 0)
            {
                var spec = Spec(new Vector3(1.4f, 0.7f, 0.6f), 3, 3, 0.65f, rare[0].water == Water.Salt ? FloorArt.Glacier : FloorArt.Moss,
                    rare[0].water == Water.Salt ? BackArt.Ice : BackArt.Waterfall, rare[0].water == Water.Salt ? Water.Salt : Water.Fresh,
                    r);
                FishTank(root, info, rare[0], spec, new Vector3(51.0f, 0, -6.4f), 0, 2, true);
                Label(root, "FISH OF THE WEEK", new Vector3(51.0f, 2.25f, -6.4f), 0, 0.28f, H("ff8a2a"));
            }
            LoadProf.Mark("salt+rare");
            yield return null;
            var items = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.cat == ItemCat.Plant && !PropArt.IsNatural(d.model))
                items.Add(d.id);
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.cat == ItemCat.Decor && !PropArt.IsNatural(d.model))
                items.Add(d.id);
            var scapes = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && PropArt.IsNatural(d.model)) scapes.Add(d.id);
            var beds = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.substrate >= 0) beds.Add(d.id);
            beds.Add(ItemDB.SaltMix);
            var food = ItemDB.All.Find(d => d.cat == ItemCat.Supply && d.model == PM.None);
            if (food != null) beds.Add(food.id);
            int next = 0;
            const float GW = 6f, GH = 1.5f, GD = 0.9f;
            const int GL = 3;
            foreach (var gz in new[] { -5.2f, -2.4f, 0.4f, -1.4f })
            {
                // the back one holds everything for the bottom of a tank, the next two plants and decor, the one on the right the pieces of
                // the aquascapes
                bool floors = gz < -4f, nat = gz == -1.4f;
                var stock = floors ? beds : nat ? scapes : items;
                int PerRow = floors ? 5 : nat ? Mathf.Max(7, (stock.Count + 5) / 6) : 7;
                if (floors || nat || gz == -2.4f) next = 0;
                var g = new MB();
                TownArt.StoreShelf(g, GW, GH, GD, GL, C("1a8a9a"), C("f4f0e4"), false);
                g.Box(new Vector3(0, GH * 0.5f, 0), new Vector3(GW - 0.1f, GH - 0.1f, 0.04f), C("cfe8ec"));
                var gc = new Vector3(nat ? 50.6f : 43.0f, 0, gz);
                if (nat)
                {
                    SignBoard(root, "AQUASCAPING", gc + new Vector3(0, GH + 0.34f, 0), 0, new Vector2(2.6f, 0.42f), C("2a5a3a"),
                        C("f4f0e4"), H("f4f0e4"), 0.3f);
                    SignBoard(root, "AQUASCAPING", gc + new Vector3(0, GH + 0.34f, -0.02f), 180, new Vector2(2.6f, 0.42f), C("2a5a3a"),
                        C("f4f0e4"), H("f4f0e4"), 0.3f);
                }
                EnvArt.Obj("Gondola", g, root, gc, 0, false);
                Solid(gc + new Vector3(0, GH * 0.5f, 0), new Vector3(GW, GH, GD));
                foreach (var face in new[] { 1f, -1f })
                    for (int lv = 0; lv < GL; lv++)
                        for (int k = 0; k < PerRow && next < stock.Count; k++)
                        {
                            float x = gc.x + (k - (PerRow - 1) * 0.5f) * (GW - 0.3f) / PerRow;
                            var p = new Vector3(x, TownArt.ShelfY(GH, GL, lv), gc.z + face * GD * 0.25f);
                            ShopItem(root, info, StoreFish, stock[next++], p, face > 0 ? 0
                                : 180, new Vector3(floors ? 0.9f : nat ? (GW - 0.4f) / PerRow : 0.74f, (GH - 0.2f) / GL - 0.1f, GD * 0.42f),
                                GD * 0.25f + 0.014f);
                            yield return null;
                        }
            }
            // the backdrop gallery on the left wall: a framed sample of every one, on three ledges
            {
                var led = new MB();
                const float GZ = -4.75f, GLen = 7.5f;
                led.RoundBox(new Vector3(0.03f, 1.33f, 0), new Vector3(0.05f, 2.2f, GLen + 0.2f), 0.02f, C("e6dcc4"), 1);
                for (int row = 0; row < 3; row++)
                {
                    float y = 0.42f + row * 0.7f;
                    led.RoundBox(new Vector3(0.14f, y, 0), new Vector3(0.2f, 0.035f, GLen), 0.01f, C("1a8a9a"), 1);
                    led.RoundBox(new Vector3(0.24f, y - 0.012f, 0), new Vector3(0.02f, 0.075f, GLen), 0.008f, C("f4f0e4"), 1);
                }
                EnvArt.Obj("BackdropWall", led, root, new Vector3(X0 + 0.02f, 0, GZ), 0, false);
                Solid(new Vector3(X0 + 0.14f, 1.2f, GZ), new Vector3(0.26f, 2.4f, GLen));
                var backs = new List<ItemDef>();
                foreach (var d in ItemDB.All) if (d.backdrop > 0 && !d.land) backs.Add(d);
                int per = Mathf.Max(8, (backs.Count + 2) / 3);
                for (int i = 0; i < backs.Count; i++)
                {
                    ShopItem(root, info, StoreFish, backs[i].id,
                        new Vector3(X0 + 0.15f, 0.44f + (2 - i / per) * 0.7f, GZ + ((per - 1) * 0.5f - i % per) * 7.36f / per), 90,
                        new Vector3(5.76f / per, 0.5f, 0.17f), 0.137f);
                    yield return null;
                }
                Label(root, "BACKDROPS", new Vector3(X0 + 0.12f, 2.72f, GZ), 90, 0.34f, H("1a6a7a"));
                StoreLamp(root, new Vector3(X0 + 1.7f, 2.7f, GZ), H("fff0d8"), 6f, 0.9f);
            }
            LoadProf.Mark("racks");
            var counter = new MB();
            TownArt.CounterTill(counter, 3.2f, C("1a8a9a"), C("f4f0e4"));
            EnvArt.Obj("Counter", counter, root, new Vector3(X0 + 2.7f, 0, 1.2f), 90);
            info.keepers.Add(new Keeper { pos = new Vector3(X0 + 1.5f, 0, 1.2f), yaw = 90, look = 3, store = StoreFish,
                lines = new[] { "Welcome to Reef & Ripple!", "Bags are free. Fish are not.", "Please don't tap the glass.",
                    "Fresh stock every morning!", "Hold a bag and buy more of the same: same bag!" } });
            Label(root, "Buy fish right out of the tanks. Same fish again? Same bag!", new Vector3(X0 + 0.12f, 2.3f, 1.2f), 90, 0.16f,
                H("1a5a6a"));
            // decoration: posters, plants, bubble columns, a rug
            EnvArt.Obj("Poster", EnvArt.FishPoster(new Vector2(1.0f, 1.3f), C("2fb8e0"), C("ffd040")), root,
                new Vector3(X0 + 0.08f, 1.5f, 3.2f), 90, false);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.3f), root, new Vector3(X1 - 0.8f, 0, Z1 - 0.8f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.1f), root, new Vector3(X1 - 2.6f, 0, Z1 - 0.7f), 0);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.6f, 1.6f), C("1a8a9a"), C("ffd040")), root, new Vector3(CX, 0, Z1 - 1.2f), 0, false);
            var bub = new MB();
            foreach (var bx in new[] { -1.6f, 1.6f })
            {
                bub.Cylinder(new Vector3(bx, 0, 0), 0.2f, 0.28f, 0.28f, 16, C("2a3040"));
                bub.Cylinder(new Vector3(bx, 0.2f, 0), 1.7f, 0.2f, 0.2f, 16, G("40c8ff"));
                bub.Cylinder(new Vector3(bx, 1.9f, 0), 0.12f, 0.26f, 0.26f, 16, C("2a3040"));
            }
            EnvArt.Obj("BubbleColumns", bub, root, new Vector3(CX, 0, 2.5f), 0);
            // a school of hanging fish mobiles
            var mob = new MB();
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(40f + i * 3.6f, 2.7f + (i % 2) * 0.2f, -4.5f + (i % 3) * 1.2f);
                mob.Cylinder(p + new Vector3(0, 0.5f, 0), 0.4f, 0.005f, 0.005f, 4, C("a8acb4"));
                mob.Push(p, Quaternion.Euler(0, 0, 90));
                TownArt.FishStatue(mob, Vector3.zero, 0.22f, TownArt.CarColors[i * 2 % TownArt.CarColors.Length]);
                mob.Pop();
            }
            EnvArt.Obj("Mobiles", mob, root, Vector3.zero, 0, false);
            // cars parked out front
            for (int i = 0; i < 6; i++)
            {
                if (i == 2 || i == 3 || rng.NextDouble() < 0.45) continue; // keep the walk to the door clear
                ParkedCar(new Vector3(38.85f + i * 2.7f, 0, 8.0f), rng.NextDouble() < 0.5 ? 0 : 180, rng);
            }
            // palms either side of the door (nature pack only; their own Random)
            if (NatureArt.Has)
                foreach (var px in new[] { 33.6f, 58.4f })
                {
                    var pr = new System.Random((int)(px * 10));
                    var pp = V(px, 6.2f);
                    Put(NatureArt.Tree(NatureArt.Kind.Palm, pr, false, 0.85f), pp, pr.Next(360));
                    Solid(pp + Vector3.up, new Vector3(0.4f, 2f, 0.4f));
                }
        }

        // ------------------------------------------------------------------ Sparky's Spares: equipment, spare parts, repairs
        static void ElectroStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = -66f, X1 = -46f, Z0 = 27f, Z1 = 41f, CX = -56f;
            var ext = new ExtStyle { wall = 1, wallC = H("c8644a"), wallC2 = H("e0d8cc"), trim = H("2a2c34"), roof = 1,
                awning = H("ffd040"), canopy = true, door = H("ffd040"), plinth = H("5a5e66") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1),
                StoreStyle("f0ece4", "e0dcd4", 0, "5a5e66", "4a4e56", 2, "ffd040", ext),
                new List<Vector4> { new Vector4(1, 0, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(1, -6f, 4f, 1.8f), new Vector4(1, 6f, 4f, 1.8f) });
            SignBoard(root, "SPARKY'S SPARES", new Vector3(CX, 3.55f, Z0 - 0.25f), 180, new Vector2(7.2f, 1.0f), C("2a2c34"), C("ffd040"),
                H("ffd040"), 0.6f, true);
            SignBoard(root, "pumps · heaters · lights · repairs", new Vector3(CX, 2.85f, Z0 - 0.24f), 180, new Vector2(4.2f, 0.36f),
                C("ffd040"), C("2a2c34"), H("2a2c34"), 0.2f);
            StoreLamp(root, new Vector3(-61f, 3.1f, 34f), H("fff4e0"), 10f, 1.0f);
            StoreLamp(root, new Vector3(-51f, 3.1f, 34f), H("fff4e0"), 10f, 1.0f);
            for (int i = 0; i < 4; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("e8e8e0")), root, new Vector3(-62.5f + i * 4.6f, 3.6f, 34f), 0, false);
            // back wall: equipment + spare parts
            var equip = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && !d.land && d.cat == ItemCat.Equipment) equip.Add(d.id);
            equip.Insert(0, ItemDB.SpareParts); // first: the shelf has only so many places
            {
                const float W = 8.4f, Hh = 2.1f, D = 0.55f;
                const int L = 3, Per = 6;
                var sh = new MB();
                TownArt.StoreShelf(sh, W, Hh, D, L, C("2a2c34"), C("d8d4cc"));
                var sc = new Vector3(-58f, 0, Z1 - 0.4f);
                EnvArt.Obj("WallShelf", sh, root, sc, 180, false);
                Solid(sc + new Vector3(0, Hh * 0.5f, 0), new Vector3(W, Hh, D));
                int n = 0;
                for (int lv = 0; lv < L; lv++)
                    for (int k = 0; k < Per && n < equip.Count; k++)
                    {
                        var p = new Vector3(sc.x - (k - (Per - 1) * 0.5f) * (W - 0.4f) / Per, TownArt.ShelfY(Hh, L, lv), sc.z - 0.04f);
                        ShopItem(root, info, StoreElectro, equip[n++], p, 180, new Vector3(1.1f, (Hh - 0.2f) / L - 0.12f, D * 0.7f),
                            D * 0.5f - 0.04f + 0.014f);
                    }
                Label(root, "EQUIPMENT", new Vector3(sc.x, Hh + 0.35f, sc.z - 0.1f), 180, 0.3f, H("2a2c34"));
            }
            // left wall: tool upgrades on a pegboard shelf
            var tools = new List<int>();
            foreach (var d in ItemDB.All) if (!d.hidden && d.cat == ItemCat.Tool) tools.Add(d.id);
            {
                const float W = 7.5f, Hh = 1.6f, D = 0.5f;
                const int L = 2, Per = 5;
                var pb = new MB();
                TownArt.Pegboard(pb, W, 1.2f, C("c8a070"));
                EnvArt.Obj("Pegboard", pb, root, new Vector3(X0 + 0.12f, 2.25f, 34.5f), 90, false);
                var sh = new MB();
                TownArt.StoreShelf(sh, W, Hh, D, L, C("2a2c34"), C("d8d4cc"), false);
                var sc = new Vector3(X0 + 0.4f, 0, 34.5f);
                EnvArt.Obj("ToolShelf", sh, root, sc, 90, false);
                Solid(sc + new Vector3(0, Hh * 0.5f, 0), new Vector3(D, Hh, W));
                int n = 0;
                for (int lv = 0; lv < L; lv++)
                    for (int k = 0; k < Per && n < tools.Count; k++)
                    {
                        var p = new Vector3(sc.x + 0.04f, TownArt.ShelfY(Hh, L, lv), sc.z + (k - (Per - 1) * 0.5f) * (W - 0.4f) / Per);
                        ShopItem(root, info, StoreElectro, tools[n++], p, 90, new Vector3(1.1f, (Hh - 0.2f) / L - 0.12f, D * 0.7f),
                            D * 0.5f - 0.04f + 0.014f);
                    }
                Label(root, "TOOL UPGRADES", new Vector3(X0 + 0.15f, 3.2f, 34.5f), 90, 0.3f, H("2a2c34"));
            }
            // right wall: a wall of TVs
            var tvs = new MB();
            TownArt.TvWall(tvs, 4, 2, rng);
            EnvArt.Obj("TvWall", tvs, root, new Vector3(X1 - 0.12f, 0, 36.5f), -90, false);
            // repair desk with the technician behind it
            info.repairDesk = new Vector3(-50.5f, 0, 37.2f);
            var desk = new MB();
            desk.Box(new Vector3(0, 0.95f, 0), new Vector3(2.6f, 0.08f, 1.0f), C("8a6a4a"));
            foreach (var x in new[] { -1.2f, 1.2f }) desk.Box(new Vector3(x, 0.47f, 0), new Vector3(0.1f, 0.94f, 0.9f), C("2a2c34"));
            desk.Box(new Vector3(0, 0.5f, 0.45f), new Vector3(2.4f, 0.8f, 0.04f), C("ffd040"));
            desk.RoundBox(new Vector3(-0.8f, 1.08f, -0.2f), new Vector3(0.36f, 0.18f, 0.3f), 0.03f, C("3a3a44"), 1);   // soldering station
            desk.Box(new Vector3(-0.8f, 1.12f, -0.04f), new Vector3(0.2f, 0.06f, 0.01f), G("ff6a3a"));
            desk.Cylinder(new Vector3(0.6f, 0.99f, -0.1f), 0.5f, 0.015f, 0.015f, 6, C("5a5e66"));                       // magnifier lamp
            desk.Torus(new Vector3(0.6f, 1.5f, 0.05f), 0.12f, 0.02f, 14, 4, C("5a5e66"));
            desk.Disc(new Vector3(0.6f, 1.5f, 0.05f), 0.11f, 14, Vector3.up, G("fff0c0"));
            for (int i = 0; i < 4; i++) desk.Sphere(new Vector3(0.1f + i * 0.12f, 1.0f, 0.2f), 0.03f, TownArt.CarColors[i], 4, 6);
            Station(root, IK.RepairDesk, desk, info.repairDesk, 180, "PARTS COUNTER", H("ffd040"));
            info.keepers.Add(new Keeper { pos = info.repairDesk + new Vector3(0, 0, 1.0f), yaw = 180, look = 5, store = StoreElectro,
                lines = new[] { "Broken pump? Hand it over.", "I fix anything that hums.",
                    "Bring broken gear here, I'll fix it on the spot.", "Don't lick the batteries." } });
            // till by the door
            var till = new MB();
            TownArt.CounterTill(till, 2.6f, C("2a2c34"), C("ffd040"));
            EnvArt.Obj("Counter", till, root, new Vector3(-62.0f, 0, 30.2f), 90);
            info.keepers.Add(new Keeper { pos = new Vector3(-63.2f, 0, 30.2f), yaw = 90, look = 7, store = StoreElectro,
                lines = new[] { "Welcome to Sparky's!", "If it hums, we sell it.", "Batteries not included. Ever.",
                    "Cheaper than online, and no waiting!" } });
            // clutter: cable reels, boxes, a neon OPEN in the window
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(0.8f, 0.6f, 0.6f), C("b08850")), root, new Vector3(-48f, 0, 39.5f), 15);
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(0.6f, 0.5f, 0.6f), C("a07840")), root, new Vector3(-48.2f, 0.6f, 39.6f), 40);
            var reel = new MB();
            foreach (var x in new[] { -0.3f, 0.3f })
            {
                reel.Push(new Vector3(x, 0.5f, 0), Quaternion.Euler(0, 0, 90));
                reel.Cylinder(new Vector3(0, -0.06f, 0), 0.12f, 0.5f, 0.5f, 18, C("b08050"));
                reel.Pop();
            }
            reel.Push(new Vector3(0, 0.5f, 0), Quaternion.Euler(0, 0, 90));
            reel.Cylinder(new Vector3(0, -0.3f, 0), 0.6f, 0.38f, 0.38f, 18, C("e84a4a"));
            reel.Pop();
            EnvArt.Obj("CableReel", reel, root, new Vector3(-53.5f, 0, 39.8f), 0);
            var neon = new MB();
            neon.RoundBox(Vector3.zero, new Vector3(1.2f, 0.5f, 0.04f), 0.08f, C("1a1a22"), 1);
            EnvArt.Obj("Neon", neon, root, new Vector3(-50f, 1.8f, Z0 + 0.3f), 180, false);
            Label(root, "OPEN", new Vector3(-50f, 1.8f, Z0 + 0.27f), 180, 0.34f, H("ff4fa0"), true);
            EnvArt.Obj("Rug", EnvArt.Rug(new Vector2(2.6f, 1.6f), C("2a2c34"), C("ffd040")), root, new Vector3(CX, 0, Z0 + 1.2f), 0, false);
        }

        // ------------------------------------------------------------------ Glass Act: tanks and custom builds
        static void GlassStore(Transform root, LocInfo info, System.Random rng)
        {
            const float X0 = 102f, X1 = 128f, Z0 = -14f, Z1 = 4f, PX = 116f;
            var ext = new ExtStyle { wall = 4, wallC = H("dfe6ea"), trim = H("2a6ab0"), roof = 1, canopy = false, door = H("2a6ab0"),
                plinth = H("5a6a7a") };
            Room(root, new Vector3(X0, 0, Z0), new Vector3(X1, 0, Z1),
                StoreStyle("f4f6f8", "e4e8ec", 0, "c8ccd0", "b8bcc0", 2, "2a6ab0", ext),
                new List<Vector4> { new Vector4(0, -7f, 2.2f, 2.7f) },
                new List<Vector4> { new Vector4(0, -2f, 4f, 2.0f), new Vector4(0, -11f, 1.6f, 1.6f) });
            SignBoard(root, "GLASS ACT", new Vector3(X0 + 6f, 3.6f, Z1 + 0.25f), 0, new Vector2(5.0f, 1.0f), C("2a6ab0"), C("bfe6f0"),
                H("ffffff"), 0.66f);
            SignBoard(root, "custom aquariums and terrariums · any size", new Vector3(X0 + 6f, 2.95f, Z1 + 0.24f), 0,
                new Vector2(4.4f, 0.34f), C("ffffff"), C("2a6ab0"), H("2a5a8a"), 0.18f);
            // a (closed) roll-up workshop door on the front
            var roll = new MB();
            roll.Box(new Vector3(0, 1.7f, 0), new Vector3(4.2f, 3.4f, 0.06f), C("a8b0bc"));
            for (float y = 0.2f; y < 3.4f; y += 0.22f) roll.Box(new Vector3(0, y, 0.035f), new Vector3(4.2f, 0.03f, 0.01f), C("8a929e"));
            roll.Box(new Vector3(0, 3.45f, 0.05f), new Vector3(4.6f, 0.2f, 0.2f), C("2a6ab0"));
            EnvArt.Obj("RollDoor", roll, root, new Vector3(123f, 0, Z1 + 0.2f), 0, false);
            StoreLamp(root, new Vector3(108f, 3.1f, -5f), H("f4f8ff"), 11f, 1.1f);
            StoreLamp(root, new Vector3(122f, 3.1f, -6f), H("fff4e0"), 11f, 1.0f);
            for (int i = 0; i < 2; i++)
                EnvArt.Obj("CeilLamp", EnvArt.CeilingLamp(C("f0f0f0")), root, new Vector3(105.5f + i * 6f, 3.6f, -5f), 0, false);
            // glass partition between showroom and workshop, open at the front
            var part = new MB();
            part.Box(new Vector3(0, 0.5f, 0), new Vector3(0.14f, 1.0f, 12.6f), C("2a6ab0"));
            for (float z = -6.2f; z <= 6.21f; z += 2.1f) part.Box(new Vector3(0, 1.8f, z), new Vector3(0.1f, 3.6f, 0.08f), C("2a6ab0"));
            var pc = new Vector3(PX, 0, Z0 + 6.4f);
            EnvArt.Obj("Partition", part, root, pc, 0, false);
            Solid(pc + new Vector3(0, 1.8f, 0), new Vector3(0.16f, 3.6f, 12.6f));
            var pg = new MB();
            pg.Box(new Vector3(0, 2.3f, 0), new Vector3(0.02f, 2.6f, 12.5f), new Color32(255, 255, 255, 255));
            var pgo = Mats.MakeObj("PartitionGlass", pg.ToMesh("partglass"), Mats.Glass(), root, false);
            pgo.transform.localPosition = pc;
            // showroom tanks with fish
            var r = new System.Random(rng.Next());
            var t1 = TankView.Build(root, Spec(new Vector3(2.2f, 0.7f, 0.6f), 1, 1, 0.65f, FloorArt.Grass, BackArt.Plants, Water.Fresh, r),
                new Vector3(106f, 0, Z0 + 0.75f), 0, 650);
            var t2 = TankView.Build(root, Spec(new Vector3(1.6f, 0.9f, 0.7f), 5, 4, 0.5f, FloorArt.Coral, BackArt.Reef, Water.Salt, r),
                new Vector3(111.5f, 0, Z0 + 0.85f), 0, 651);
            foreach (var (tv, w) in new[] { (t1, Water.Fresh), (t2, Water.Salt) })
            {
                tv.SetWater(0.95f, 0f, w);
                var lt = tv.gameObject.AddComponent<LocalTank>();
                lt.tank = tv;
                var sp = StoreFishList(r, w, 2, 1);
                foreach (var s in sp) lt.AddFish(s, 4);
                info.storeTanks.Add(tv.transform);
                PropView.Create(PM.Driftwood, tv.decorRoot, false, false).transform.localPosition = new Vector3(-0.4f, tv.baseY, 0);
                PropView.Create(w == Water.Salt ? PM.BrainCoral : PM.AmazonSword, tv.decorRoot, false, false).transform.localPosition =
                    new Vector3(0.35f, tv.baseY, -0.05f);
            }
            Label(root, "BUILT HERE", new Vector3(109f, 2.6f, Z0 + 0.12f), 0, 0.34f, H("2a6ab0"));
            // stock tanks in their boxes along the partition
            var stock = new List<int> { ItemDB.TankNano, ItemDB.TankStd, ItemDB.TankBig, ItemDB.TankReef, ItemDB.TableCase };
            var plinth = new MB();
            plinth.Box(new Vector3(0, 0.1f, 0), new Vector3(1.4f, 0.2f, 10.6f), C("2a3040"));
            EnvArt.Obj("Plinth", plinth, root, new Vector3(PX - 1.0f, 0, -6.6f), 0);
            for (int i = 0; i < stock.Count; i++)
                ShopItem(root, info, StoreGlass, stock[i], new Vector3(PX - 1.0f, 0.2f, -10.8f + i * 2.1f), -90,
                    new Vector3(1.0f, 0.7f, 0.9f));
            // the custom-tank counter with the preview podium in front of it
            info.glassPreview = new Vector3(109f, 0, -6.2f);
            var pod = new MB();
            TownArt.Podium(pod, 2.0f);
            EnvArt.Obj("Podium", pod, root, info.glassPreview, 0);
            info.tankCounter = new Vector3(103.6f, 0, -6.2f);
            var cmb = new MB();
            TownArt.CounterTill(cmb, 2.4f, C("2a6ab0"), C("f4f6f8"));
            // a tablet with the designer on it
            cmb.Box(new Vector3(-0.3f, 1.35f, 0), new Vector3(0.7f, 0.45f, 0.04f), C("1a1a22"));
            cmb.Box(new Vector3(-0.3f, 1.35f, 0.022f), new Vector3(0.62f, 0.37f, 0.005f), G("40e0ff"));
            Station(root, IK.TankCounter, cmb, info.tankCounter, 90, "CUSTOM TANKS", H("40e0ff"));
            info.keepers.Add(new Keeper { pos = info.tankCounter + new Vector3(-1.0f, 0, 0), yaw = 90, look = 9, store = StoreGlass,
                lines = new[] { "Welcome to Glass Act!", "Any size, any style. Tell me your dream tank.",
                    "Custom tanks are built while you wait.", "Mind the silicone, it's still wet." } });
            // workshop: glass rack, cutting table, the build bay where orders come together
            var rack = new MB();
            TownArt.GlassRack(rack, 6);
            EnvArt.Obj("GlassRack", rack, root, new Vector3(126.4f, 0, -4.5f), 90);
            var cut = new MB();
            TownArt.CuttingTable(cut);
            EnvArt.Obj("CuttingTable", cut, root, new Vector3(121.5f, 0, -1.6f), 0);
            info.buildBay = new Vector3(122f, 0, -10.6f);
            var bay = new MB();
            TownArt.BuildBay(bay);
            EnvArt.Obj("BuildBay", bay, root, info.buildBay, 0, false);
            Solid(info.buildBay + new Vector3(0, 0.1f, 0), new Vector3(3.4f, 0.2f, 2.0f));
            info.glassBay = new Vector3(119.0f, 0, -7.4f);
            var pad = new MB();
            pad.Box(new Vector3(0, 0.005f, 0), new Vector3(1.8f, 0.01f, 1.6f), C("ffd040"));
            pad.Box(new Vector3(0, 0.008f, 0), new Vector3(1.6f, 0.01f, 1.4f), C("3a3a44"));
            EnvArt.Obj("PickupPad", pad, root, info.glassBay, 0, false);
            Label(root, "PICK-UP", info.glassBay + new Vector3(0, 0.02f, 0.9f), 0, 0.2f, H("ffd040")).transform.localRotation =
                Quaternion.Euler(90, 180, 0);
            info.keepers.Add(new Keeper { pos = new Vector3(123.9f, 0, -8.9f), yaw = -135, look = 11, store = StoreGlass,
                lines = new[] { "Measure twice, cut once.", "Silicone is drying. Don't poke it.",
                    "Your tank will be on the pad when it's done.", "I've cut myself zero times. Today." } });
            EnvArt.Obj("Crate", EnvArt.Crate(new Vector3(1.0f, 0.8f, 1.0f), C("b08850")), root, new Vector3(126.5f, 0, -12.6f), 10);
            EnvArt.Obj("Barrel", EnvArt.Barrel(C("2a6ab0")), root, new Vector3(126.6f, 0, -0.8f), 0);
            EnvArt.Obj("Plant", EnvArt.PottedPlant(rng, 1.2f), root, new Vector3(X0 + 0.7f, 0, Z1 - 0.7f), 0);
            // a Glass Act van in the yard
            var gv = new MB();
            TownArt.Car(gv, C("f4f6f8"), 3);
            gv.Box(new Vector3(0.88f, 0.9f, 0), new Vector3(0.02f, 0.3f, 2.6f), C("2a6ab0"));
            gv.Box(new Vector3(-0.88f, 0.9f, 0), new Vector3(0.02f, 0.3f, 2.6f), C("2a6ab0"));
            Put(gv, new Vector3(124f, 0, 8.3f), 90);
            Solid(new Vector3(124f, 0.75f, 8.3f), new Vector3(4.6f, 1.5f, 1.8f));
        }

        // ------------------------------------------------------------------ neighbours along every street
        static readonly (string name, string wall, string awn)[] ShopNames =
        {
            ("THE BUBBLE TEA HOUSE", "f0d8c8", "ff8ab8"), ("SPIN CYCLE LAUNDROMAT", "cfe0ec", "3a8ae0"),
            ("OLD TOM'S BAIT & TACKLE", "e8d0a0", "3a7a4a"),
            ("LOAF STORY BAKERY", "f4e8d0", "e8503a"), ("POST & PARCELS", "f4f2ec", "2a5aa0"),
            ("THE SALTY SPOON DINER", "c8e8e0", "e84a4a"),
            ("CLIP JOINT BARBERS", "f0d0c8", "3a3a44"), ("BOOKWORM BOOKS", "d8e8c8", "5a3a8a"), ("PIZZA PLAICE", "f4e0c8", "e8403a"),
            ("PAWS & WHISKERS PETS", "e0f0e8", "2fb8a0"), ("GILLY BEAN COFFEE", "e8d8c8", "8a5a3a"),
            ("KELP YOURSELF HEALTH FOOD", "d8ecd0", "4a9a3a"),
            ("FIN-TASTIC FITNESS", "e0e4f0", "3a5ae0"), ("THE CODFATHER CHIPPY", "f0ecd8", "2a4a8a"),
            ("SHELL SHOCK RECORDS", "e8d0e0", "a03a8a"),
            ("SOLE SEARCHING SHOES", "f0e4d8", "c0603a"), ("WHALE OF A TOY SHOP", "f8ecc8", "ffb030"),
            ("CURRENT AFFAIRS NEWS", "ececec", "3a3a44"),
            ("TIDE & SEEK HARDWARE", "e4dccc", "d08a20"), ("THE REEL DEAL PAWN", "e8e0c8", "6a5a3a"),
            ("O'FISHAL PHARMACY", "f0f4f4", "2fa860"),
            ("SUSHI GO ROUND", "f4ece0", "e84a4a"), ("MER-MAID CLEANERS", "e0f0f8", "40a0e0"), ("ANCHORS AWAY TRAVEL", "e8ecf4", "2a4aa0"),
            ("THE WET NOSE VET", "f0e8e0", "3aa0a0"), ("GUPPY GROCER", "e8f0d8", "5aa03a"), ("SEA-QUENCE ARCADE", "d8d0f0", "8a3ae0"),
            ("BARNACLE BANK", "e8e4dc", "2a5a3a"), ("FLOUNDER FLOWERS", "f4e0e8", "e86aa0"), ("CORAL CUTS SALON", "f8e0d8", "ff7a6a"),
        };
        static readonly string[] FlatWalls = { "e8dcc8", "d8c8b8", "cfd8e0", "e0d0c0", "c8d8c8", "e8e0d0", "d0c4d8" };

        /// <summary>The axis-aligned footprint of local bounds placed at a point with a yaw.</summary>
        static Rect RectOf(Vector3 at, float yaw, float x0, float x1, float z0, float z1)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            float ax = float.MaxValue, az = float.MaxValue, bx = float.MinValue, bz = float.MinValue;
            foreach (var x in new[] { x0, x1 })
                foreach (var z in new[] { z0, z1 })
                {
                    var p = at + q * new Vector3(x, 0, z);
                    ax = Mathf.Min(ax, p.x);
                    az = Mathf.Min(az, p.z);
                    bx = Mathf.Max(bx, p.x);
                    bz = Mathf.Max(bz, p.z);
                }
            return Rect.MinMaxRect(ax, az, bx, bz);
        }

        // ------------------------------------------------------------------ Mega Mart (across Main Street from Reef & Ripple)
        static void MegaMart(Transform root, System.Random rng)
        {
            var mm = new MB();
            TownArt.Storefront(mm, rng, 32f, 14f, 2, C("f4f2ec"), C("e84a4a"), C("e84a4a"), true, false);
            var at = new Vector3(47f, 0, 45.2f);
            Put(mm, at, 180);
            Solid(at + new Vector3(0, 3f, 7f), new Vector3(32f, 6f, 14f));
            SignBoard(root, "MEGA MART", at + new Vector3(0, 7.4f, -0.4f), 180, new Vector2(9f, 1.8f), C("e84a4a"), C("ffd040"),
                H("fff8e8"), 1.0f);
            SignBoard(root, "open 24/7 · everything · probably", at + new Vector3(0, 3.6f, -0.35f), 180, new Vector2(7f, 0.5f), C("2a2c34"),
                C("e84a4a"), H("ffd040"), 0.24f);
            var tr = new MB();
            for (int i = 0; i < 5; i++)
            {
                tr.Box(new Vector3(i * 0.35f, 0.55f, 0), new Vector3(0.55f, 0.4f, 0.8f), C("a8acb4"));
                tr.Box(new Vector3(i * 0.35f, 0.15f, 0), new Vector3(0.5f, 0.05f, 0.75f), C("5a5e66"));
                tr.Box(new Vector3(i * 0.35f, 0.85f, -0.42f), new Vector3(0.5f, 0.04f, 0.04f), C("e84a4a"));
            }
            Put(tr, new Vector3(33.5f, 0, 42.6f), 90);
            Solid(new Vector3(34.2f, 0.5f, 42.6f), new Vector3(2.2f, 1f, 1.2f));
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 11; i++)
                {
                    if (rng.NextDouble() < 0.4) continue;
                    // (Scales & Tails; the same random numbers as ever)
                    if (32.85f + i * 2.7f > ScalesLot.xMin - 2f)
                    {
                        rng.Next();
                        rng.Next();
                        continue;
                    }
                    ParkedCar(new Vector3(32.85f + i * 2.7f, 0, row == 0 ? 29.0f : 37.6f), row == 0 ? 180 : 0, rng);
                }
        }

        static void GasStation(Transform root, System.Random rng)
        {
            var gs = new MB();
            TownArt.GasStation(gs, Vector3.zero);
            var at = new Vector3(115f, 0, 30.5f);
            Put(gs, at);
            foreach (var x in new[] { -4.5f, 4.5f }) foreach (var z in new[] { -2.5f, 2.5f })
                Solid(at + new Vector3(x, 2.4f, z), new Vector3(0.4f, 4.8f, 0.4f));
            foreach (var z in new[] { -1.6f, 1.6f }) Solid(at + new Vector3(0, 0.9f, z), new Vector3(4.4f, 1.8f, 0.6f));
            var kiosk = new MB();
            TownArt.Storefront(kiosk, rng, 10f, 6f, 1, C("f4f2ec"), C("e8403a"), C("e8403a"), true);
            Put(kiosk, at + new Vector3(0, 0, 10.5f), 180);
            Solid(at + new Vector3(0, 2f, 13.5f), new Vector3(10f, 4f, 6f));
            SignBoard(root, "FUEL UP", at + new Vector3(0, 5.15f, -3.8f), 180, new Vector2(4f, 0.6f), C("e8403a"), C("f4f2ec"), H("ffffff"),
                0.42f);
        }

        // ------------------------------------------------------------------ lamps, trees, signs, benches, bus stops, traffic lights
        static void StreetFurniture(Transform root, RoadNet net, System.Random rng)
        {
            var lamp = HouseArt.StreetLight(false);
            var mb = new MB();
            const float Kerb = RoadNet.Half + 0.38f;
            // bus stops (their shelter stands at the back of the sidewalk)
            foreach (var (p,
                yaw) in new[] { (G3(-107f, StreetZ + RoadNet.Half + 1.95f), 180f), (G3(64f, StreetZ - RoadNet.Half - 2.0f), 0f),
                    (G3(Ave2 + RoadNet.Half + 1.95f, SouthZ + 12f), 270f),
                (G3(66f, NorthZ + RoadNet.Half + 1.95f), 180f), (G3(24f, UpZ - RoadNet.Half - 2.0f), 0f),
                (G3(-90f, HarbourZ - RoadNet.Half - 2.0f), 0f) })
            {
                TownArt.BusStop(mb, p, yaw);
                var q = Quaternion.Euler(0, yaw, 0);
                Solid(p + q * new Vector3(0, 1.2f, -0.62f), new Vector3(3.4f, 2.4f, 0.2f), yaw);
                keepFree.Add(MM(p.x - 3f, p.z - 3f, p.x + 3f, p.z + 3f));
            }
            // along every road: lamps, hydrants, bins and street trees on both sides
            for (int ei = 0; ei < net.edges.Count; ei++)
            {
                var e = net.edges[ei];
                float s0 = net.DrawClear(e.a) + 3.5f, s1 = e.len - net.DrawClear(e.b) - 3.5f;
                int k = 0;
                for (float s = s0 + 4f; s < s1; s += 9f, k++)
                {
                    var p = RoadNet.At(e.pts, e.cum, s, out var d);
                    var right = new Vector3(d.z, 0, -d.x).normalized;
                    float sg = k % 2 == 0 ? 1f : -1f;
                    var kerb = p + right * sg * Kerb;
                    float face = YawOf(-right * sg);
                    if (Clear(kerb))
                    {
                        Put(lamp, kerb, face);
                        Solid(kerb + Vector3.up * 2f, new Vector3(0.2f, 4f, 0.2f));
                        // something else on the kerb now and then, two metres on
                        var extra = kerb + d * 2.2f;
                        double r = rng.NextDouble();
                        if (Clear(extra))
                        {
                            if (r < 0.14)
                            {
                                TownArt.Hydrant(mb, extra);
                                Solid(extra + Vector3.up * 0.35f, new Vector3(0.3f, 0.7f, 0.3f));
                            }
                            else if (r < 0.26)
                            {
                                Put(TrashBin(C("3a7a4a")), extra);
                                Solid(extra + Vector3.up * 0.4f, new Vector3(0.6f, 0.8f, 0.6f));
                            }
                            else if (r < 0.31) TownArt.Bollard(mb, extra);
                        }
                    }
                    // a street tree on the lawn behind the sidewalk, either side
                    foreach (var tsg in new[] { 1f, -1f })
                    {
                        if (rng.NextDouble() < 0.45) continue;
                        var tp = p + d * (4.5f * tsg) + right * tsg * (RoadNet.Clear + 1.1f + (float)rng.NextDouble() * 0.6f);
                        var tr = MM(tp.x - 0.8f, tp.z - 0.8f, tp.x + 0.8f, tp.z + 0.8f);
                        if (!Free(tr) || !Clear(tp) || InsideRoom(tp.x, tp.z)) continue;
                        tp = G3(tp, -0.06f);
                        Put(rng.NextDouble() < 0.35 ? Maple(rng) : Tree(rng), tp, (float)rng.NextDouble() * 360f);
                        Solid(tp + Vector3.up, new Vector3(0.35f, 2f, 0.35f));
                        taken.Add(tr);
                    }
                }
            }
            // traffic lights: a pole on the near right corner of every arm, its head over the lane
            for (int ni = 0; ni < net.nodes.Count; ni++)
            {
                if (!net.nodes[ni].lights) continue;
                foreach (var hd in LightHeads(net, ni))
                {
                    var pole = new MB();
                    Color32 dark = C("2a2e34"), lens = C("3a3e44");
                    pole.Cylinder(Vector3.zero, 5.0f, 0.09f, 0.08f, 10, dark);
                    pole.Push(new Vector3(0, 4.85f, 0), Quaternion.identity);
                    pole.Box(new Vector3(1.1f, 0, 0), new Vector3(2.3f, 0.09f, 0.09f), dark);
                    pole.Pop();
                    // the head over the lane, and a small one on the pole
                    foreach (var (hp, s) in new[] { (hd.headLocal, 1f), (new Vector3(0, 2.6f, 0.12f), 0.7f) })
                    {
                        pole.RoundBox(hp + new Vector3(0, 0, -0.02f), new Vector3(0.36f, 1.02f, 0.26f) * s, 0.04f, dark, 1);
                        for (int i = 0; i < 3; i++)
                        {
                            var lp = hp + new Vector3(0, (0.32f - i * 0.32f) * s, 0.115f * s);
                            pole.Disc(lp, 0.12f * s, 14, Vector3.forward, lens);
                            pole.Box(lp + new Vector3(0, 0.13f * s, 0.06f * s), new Vector3(0.28f, 0.02f, 0.14f) * s, dark);
                        }
                        pole.Box(hp + new Vector3(0, 0, -0.17f * s), new Vector3(0.5f, 1.16f, 0.03f) * s, C("f2c43a"));
                    }
                    Put(pole, hd.pole, hd.yaw);
                    Solid(hd.pole + Vector3.up * 2.5f, new Vector3(0.22f, 5f, 0.22f));
                }
            }
            // signs: speed limits, give way at the side roads, parking, fish crossing by the park
            foreach (var (p, yaw, kind) in new[] { (G3(-86f, StreetZ - Kerb), 270f, 0), (G3(172f, StreetZ + Kerb), 90f, 0),
                (V(55.6f, 5.4f), 0f, 2), (V(-4f, StreetZ + Kerb), 90f, 3), (V(42f, StreetZ - Kerb), 270f, 3),
                (G3(Ave1 + Kerb, SouthZ + 30f), 180f, 0), (G3(Ave3 - Kerb, NorthZ - 26f), 0f, 0) })
                TownArt.RoadSign(mb, p, yaw, kind);
            for (int ni = 0; ni < net.nodes.Count; ni++)
                foreach (var ei in net.nodes[ni].edges)
                {
                    if (!net.IsStem(ni, ei)) continue;
                    // right of the traffic coming in
                    var u = net.ArmDir(ni, ei);
                    var r = new Vector3(-u.z, 0, u.x);
                    TownArt.RoadSign(mb, net.nodes[ni].p + u * 10.4f + r * Kerb, YawOf(u), 1);
                }
            TownArt.BikeRack(mb, new Vector3(18f, 0, 10.4f), 0, rng);
            TownArt.BikeRack(mb, new Vector3(-20f, 0, 22.6f), 180, rng);
            Put(mb, Vector3.zero);
            // billboards out by the ring road, wherever the houses left room
            foreach (var (bx, bz, yaw, bg, ac, txt, size,
                tc) in new[] { (-135f, -10f, 90f, "2fb8d8", "ff8a3a", "BUY BUBBLES", 0.7f, "ffffff"),
                    (202f, 46f, -90f, "ffd040", "e84a4a", "GLASS ACT · custom tanks", 0.45f, "2a2c34"),
                (-136f, 52f, 90f, "e84a4a", "f4f4f4", "MEGA MART · open 24/7", 0.5f, "ffffff"),
                (201f, -14f, -90f, "1f7fb8", "ffd040", "SEA LIFE BAY · this way", 0.45f, "ffffff") })
            {
                var q = Quaternion.Euler(0, yaw, 0);
                Vector3 at = default;
                bool found = false;
                for (int k = 0; k < 9 && !found; k++)
                {
                    at = G3(bx, bz + (k % 2 == 0 ? k : -k) * 3f, -0.1f);
                    var fr = RectOf(at, yaw, -4.2f, 4.2f, -0.8f, 0.8f);
                    if (!Free(fr)) continue;
                    taken.Add(fr);
                    found = true;
                }
                if (!found) continue;
                var bb = new MB();
                TownArt.Billboard(bb, Vector3.zero, 0f, C(bg), C(ac));
                Put(bb, at, yaw);
                Solid(at + Vector3.up * 2f, new Vector3(6f, 4f, 0.5f), yaw);
                Label(root, txt, at + q * new Vector3(1.0f, 6.3f, 0.14f), yaw, size, H(tc));
            }
            // street-level directions to the stores
            SignBoard(root, "<  SPARKY'S SPARES          REEF & RIPPLE  ·  GLASS ACT  >", new Vector3(-19.5f, 2.4f, 10.7f), 0,
                new Vector2(7.0f, 0.45f), C("2a5a8a"), C("f4f4f4"), H("ffffff"), 0.22f);
            var sp = new MB();
            foreach (var x in new[] { -3.2f, 3.2f }) sp.Cylinder(new Vector3(x, 0, 0), 2.2f, 0.05f, 0.05f, 8, C("a8acb4"));
            Put(sp, new Vector3(-19.5f, 0, 10.68f));
            foreach (var x in new[] { -3.2f, 3.2f }) Solid(new Vector3(-19.5f + x, 1.2f, 10.68f), new Vector3(0.14f, 2.4f, 0.14f));
        }

        /// <summary>A traffic light: where its pole stands, its head (pole-local), which way it faces, which axis it shows.</summary>
        public struct LightHead { public Vector3 pole, headLocal; public float yaw; public bool ns; }

        public static List<LightHead> LightHeads(RoadNet net, int ni)
        {
            var l = new List<LightHead>();
            var n = net.nodes[ni];
            foreach (var ei in n.edges)
            {
                var u = net.ArmDir(ni, ei);              // from the crossing out along the arm
                var r = new Vector3(-u.z, 0, u.x);        // right-hand side of the traffic coming in (it drives along -u)
                var pole = n.p + u * (RoadNet.Clear + 0.6f) + r * (RoadNet.Half + 0.45f);
                // pole-local: +z faces the oncoming cars (along u), the arm reaches over their lane (+x)
                l.Add(new LightHead { pole = pole, headLocal = new Vector3(2.15f, 4.35f, 0.12f), yaw = YawOf(u),
                    ns = RoadNet.NorthSouth(u) });
            }
            return l;
        }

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

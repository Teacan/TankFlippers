using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Marks a built-but-inert copy of a location (a job site seen from the town, or the town seen from a job):
    /// no interactions, no room lights of its own.</summary>
    public class Scenery : MonoBehaviour { }

    // ====================================================================== job sites in the town
    // The day jobs (locations 1-13, and the big venues 16-18) stand on their own level lots all over the town's hillside: the
    // villas on Hillcrest above the town, small homes on South Street, bigger ones on Harbour Road, the attractions on
    // Coast Road by the sea. Only one location is "live" at a time:
    //  * at the shop (loc 0) the town is built round the shop and every job site stands on its lot as scenery;
    //  * at a job the job's own builder runs at the origin as always, and the whole town (shop, stores, the other
    //    sites) is built round it in a frame that puts the job's lot at the origin. Drive the van into a site's
    //    driveway (or the shop's) and the world swaps to that location; the phone / van [E] still quick-travels.
    public static partial class Locations
    {
        public const float HarbourZ = -148f, CoastZ = -352f, DistW = -134f, DistE = 262f, SiteHalfW = 19f;
        /// <summary>Set false (-tf_townjobs 0) to build the jobs as the old stand-alone worlds.</summary>
        public static bool TownJobs = true;

        struct SiteDef
        {
            public int loc;
            public float x, road, yaw, halfW;

            public SiteDef(int l, float x, float road, float yaw, float halfW = SiteHalfW)
            {
                loc = l;
                this.x = x;
                this.road = road;
                this.yaw = yaw;
                this.halfW = halfW;
            }
        }

        // yaw 180: the house is north of the road (its front faces -z); yaw 0: south of it, facing +z
        static readonly SiteDef[] SiteTable =
        {
            // South Street, one terrace below Main Street
            new SiteDef(1, -60f, SouthZ, 0), new SiteDef(2, 1f, SouthZ, 0), new SiteDef(3, 46f, SouthZ, 0), new SiteDef(4, 110f, SouthZ, 0),
            // Hillcrest, the plateaus above the town
            new SiteDef(7, -80f, UpZ, 180), new SiteDef(13, -38f, UpZ, 180), new SiteDef(6, 50f, UpZ, 180),
            new SiteDef(16, 98f, UpZ, 180, 17.5f),
            // Harbour Road, halfway down to the sea
            new SiteDef(8, -70f, HarbourZ, 180), new SiteDef(12, 1f, HarbourZ, 180), new SiteDef(9, 46f, HarbourZ, 180),
            new SiteDef(5, 115f, HarbourZ, 180),
            // Coast Road by the sea: the lighthouse, the water park, the Sea Life park on its huge lot, the zoo
            new SiteDef(10, -92f, CoastZ, 180), new SiteDef(11, -48f, CoastZ, 180), new SiteDef(18, 62f, CoastZ, 180, 58f),
            new SiteDef(17, 182f, CoastZ, 180, 60f),
        };

        public static bool InTownSite(int loc) => TownJobs && IsDayJob(loc);
        /// <summary>Half the width of a job's lot.</summary>
        static float SiteHW(int loc) => Site(loc, out var d) ? d.halfW : SiteHalfW;

        public static IEnumerable<int> SiteLocs()
        {
            foreach (var s in SiteTable) yield return s.loc;
        }

        static bool Site(int loc, out SiteDef d)
        {
            foreach (var s in SiteTable) if (s.loc == loc) { d = s; return true; }
            d = default;
            return false;
        }

        /// <summary>Depth of the job's main room (HouseFront puts its street at D + 12).</summary>
        static float SiteD(int loc)
        {
            switch (loc)
            {
                case 1: return 7;
                case 2: return 5;
                case 3: return 8;
                case 4: return 9;
                case 5: return 9;
                case 6: return 12;
                case 7: return 10;
                case 8: return 16;
                case 9: return 16;
                case 10: return 8;
                case 11: return 20;
                case 16: return 16;
                case 17: return 20;
                case 18: return 26;
                default: return 8;
            }
        }

        static bool IsYardJob(int loc) => loc == 12 || loc == 13;
        /// <summary>Site-local z of the centre of the street in front of the job.</summary>
        // the ocean park and the zoo are deep
        static float SiteRoadZ(int loc) => IsYardJob(loc) ? 14f : loc == 18 ? 50f : loc == 17 ? 113f : SiteD(loc) + 12f;

        /// <summary>The job's lot (site-local x/z): from behind the house to the sidewalk.</summary>
        public static Rect SiteLotLocal(int loc)
        {
            float back = IsYardJob(loc) ? -11f : loc == 18 ? -40f : loc == 17 ? -60.4f : -SiteD(loc) * 0.5f - 10f;
            float hw = SiteHW(loc);
            return Rect.MinMaxRect(-hw, back, hw, SiteRoadZ(loc) - RoadNet.Clear);
        }

        /// <summary>Where the site's origin stands in the town, and which way its front faces.</summary>
        public static void SiteFrame(int loc, out Vector3 pos, out float yaw)
        {
            Site(loc, out var d);
            yaw = d.yaw;
            float rz = SiteRoadZ(loc);
            Plan();
            pos = new Vector3(d.x, RoadH(d.x, d.road), d.yaw == 0 ? d.road - rz : d.road + rz);
        }

        static Vector3 SiteToTown(int loc, Vector3 local)
        {
            SiteFrame(loc, out var p, out var y);
            return p + Quaternion.Euler(0, y, 0) * local;
        }

        static Rect XformRect(Rect r, System.Func<Vector3, Vector3> f)
        {
            float ax = float.MaxValue, az = float.MaxValue, bx = float.MinValue, bz = float.MinValue;
            foreach (var x in new[] { r.xMin, r.xMax }) foreach (var z in new[] { r.yMin, r.yMax })
                {
                    var p = f(new Vector3(x, 0, z));
                    ax = Mathf.Min(ax, p.x);
                    az = Mathf.Min(az, p.z);
                    bx = Mathf.Max(bx, p.x);
                    bz = Mathf.Max(bz, p.z);
                }
            return Rect.MinMaxRect(ax, az, bx, bz);
        }

        /// <summary>Every location with a job site in town (tests).</summary>
        public static List<int> TownSites()
        {
            var l = new List<int>();
            foreach (var s in SiteTable) l.Add(s.loc);
            return l;
        }

        /// <summary>The lot in town coordinates (from the plan alone: the relief is built from these).</summary>
        public static Rect SiteLotTown(int loc)
        {
            Site(loc, out var d);
            float rz = SiteRoadZ(loc);
            var q = Quaternion.Euler(0, d.yaw, 0);
            var p = new Vector3(d.x, 0, d.yaw == 0 ? d.road - rz : d.road + rz);
            return XformRect(SiteLotLocal(loc), v => p + q * v);
        }

        /// <summary>A street address for the phone and the HUD.</summary>
        public static string Address(int loc)
        {
            if (!InTownSite(loc) || !Site(loc, out var d)) return "out of town";
            int n = Mathf.RoundToInt((d.x + 150f) / 8f) * 2 + (d.yaw == 180 ? 1 : 2);
            return n + (d.road == CoastZ ? " Coast Road"
                : d.road == UpZ ? " Hillcrest"
                : d.road == SouthZ ? " South Street"
                : " Harbour Road");
        }

        /// <summary>Each site's van spot in town coordinates (filled while the town builds its scenery).</summary>
        static readonly Dictionary<int, (Vector3 pos, float yaw)> siteVan = new Dictionary<int, (Vector3, float)>();
        public static bool SiteVan(int loc, out Vector3 pos, out float yaw)
        {
            if (InTownSite(loc) && siteVan.TryGetValue(loc, out var v))
            {
                pos = v.pos;
                yaw = v.yaw;
                return true;
            }
            pos = Vector3.zero;
            yaw = 0;
            return false;
        }

        // ------------------------------------------------------------------ build state
        /// <summary>> 0 while building scenery: no global lighting, no point lights, no van, no interactions.</summary>
        static int scenery;
        static bool Scenic => scenery > 0;
        /// <summary>Set while a job builds on its town lot: grounds are clipped to it, no street / neighbours of its own.</summary>
        static Rect? lotClip;
        /// <summary>The job whose lot the town leaves empty (it's built live at the origin).</summary>
        static int activeSite;
        /// <summary>Spots (root-local x/z) where no yard tree may grow (a parked van).</summary>
        static readonly List<Rect> treeKeepOut = new List<Rect>();

        static bool TreeOk(float x, float z, float margin = 1.2f)
        {
            if (lotClip.HasValue)
            {
                var l = lotClip.Value;
                if (x < l.xMin + margin || x > l.xMax - margin || z < l.yMin + margin || z > l.yMax - margin) return false;
            }
            foreach (var r in treeKeepOut) if (r.Contains(new Vector2(x, z))) return false;
            return true;
        }

        /// <summary>Clips a ground rect to the lot while a job builds in town (empty rects are skipped by the callers).</summary>
        static Rect ClipLot(Rect r)
        {
            if (!lotClip.HasValue) return r;
            var l = lotClip.Value;
            return Rect.MinMaxRect(Mathf.Max(r.xMin, l.xMin), Mathf.Max(r.yMin, l.yMin), Mathf.Min(r.xMax, l.xMax),
                Mathf.Min(r.yMax, l.yMax));
        }

        /// <summary>The place that is being built (its yard asks for it).</summary>
        static int siteNow;

        static void BuildSite(int loc, System.Random rng, Transform root, LocInfo info)
        {
            siteNow = loc;
            switch (loc)
            {
                case 1: Edna(root, info, rng); break;
                case 2: Dorm(root, info, rng); break;
                case 3: Dentist(root, info, rng); break;
                case 4: Pemberton(root, info, rng); break;
                case 5: Sushi(root, info, rng); break;
                case 6: Villa(root, info, rng); break;
                case 7: Lab(root, info, rng); break;
                case 8: Farm(root, info, rng); break;
                case 9: Oceanarium(root, info, rng); break;
                case 10: Lighthouse(root, info, rng); break;
                case 12: Backyard(root, info, rng, 0); break;
                case 13: Backyard(root, info, rng, 1); break;
                case 16: Manor(root, info, rng); break;
                case 17: ZooHouse(root, info, rng); break;
                case 18: SeaLife(root, info, rng); break;
                default: Splashtopia(root, info, rng); break;
            }
            Halls(loc, root);
            Dress(loc, root, info);
        }

        static void StripInteract(Transform t)
        {
            foreach (var it in t.GetComponentsInChildren<Interact>(true))
                if (keep == null || !it.transform.IsChildOf(keep) || t.IsChildOf(keep))
                    Object.DestroyImmediate(it); // (the kept town's are only switched off)
            foreach (var l in t.GetComponentsInChildren<Light>(true))
                if (l.type != LightType.Directional && l.name == "PointLight"
                    && (keep == null || !l.transform.IsChildOf(keep) || t.IsChildOf(keep)))
                    Object.DestroyImmediate(l.gameObject);
        }

        /// <summary>Every job site's lot in town coordinates (reserved before the town fills its streets).</summary>
        static List<Rect> SiteLots()
        {
            var l = new List<Rect>();
            if (TownJobs) foreach (var s in SiteTable) l.Add(SiteLotTown(s.loc));
            return l;
        }

        /// <summary>One job site as scenery on its lot (called by the town builder).</summary>
        /// <summary>How many things of the town went into bigger ones (Bundle).</summary>
        static int bundled;

        static void BuildScenerySite(Transform townRoot, int loc)
        {
            SiteFrame(loc, out var p, out var y);
            var t = new GameObject("Scenery_" + loc).transform;
            t.SetParent(townRoot, false);
            t.localPosition = p;
            t.localRotation = Quaternion.Euler(0, y, 0);
            t.gameObject.AddComponent<Scenery>();
            var rects = new List<Rect>(roomRects);
            var lm = lastMin;
            var lM = lastMax;
            var keep = new List<Rect>(treeKeepOut);
            roomRects.Clear();
            treeKeepOut.Clear();
            var prevClip = lotClip;
            scenery++;
            lotClip = SiteLotLocal(loc);
            var dummy = new LocInfo();
            try { BuildSite(loc, new System.Random(31 + loc), t, dummy); }
            catch (System.Exception e) { Debug.LogException(e); }
            finally
            {
                scenery--;
                lotClip = prevClip;
                roomRects.Clear();
                roomRects.AddRange(rects);
                lastMin = lm;
                lastMax = lM;
                treeKeepOut.Clear();
                treeKeepOut.AddRange(keep);
            }
            StripInteract(t);
            foreach (var pv in t.GetComponents<ParkView>()) foreach (var m in pv.Moving()) Moves.Mark(m);
            bundled += Bundle.Join(t);
            keepSites[loc] = t.gameObject;
            siteVan[loc] = (p + Quaternion.Euler(0, y, 0) * dummy.van, y + dummy.vanYaw);
        }

        /// <summary>A day job on its town lot: the job at the origin, the town (with the shop and the other sites) round it.</summary>
        static void BuildJobInTown(int loc, System.Random rng, Transform root, LocInfo info)
        {
            SiteFrame(loc, out var sp, out var sy);
            var frame = new GameObject("TownFrame").transform;
            frame.SetParent(root, false);
            var inv = Quaternion.Euler(0, -sy, 0);
            frame.localRotation = inv;
            frame.localPosition = inv * -sp;
            frame.gameObject.AddComponent<Scenery>();
            var tinfo = new LocInfo();
            activeSite = loc;
            scenery++;
            try { Shop(frame, tinfo, new System.Random(1 * 31 + 0)); }
            finally { scenery--; activeSite = 0; }
            LoadProf.Mark("shop rest");
            StripInteract(frame);
            LoadProf.Mark("strip");
            roomRects.Clear();
            treeKeepOut.Clear();
            // the town's data, moved into this location's frame
            Vector3 P(Vector3 v) => frame.localPosition + frame.localRotation * v;
            info.town = true;
            info.townFrame = frame;
            info.roads = tinfo.roads != null ? tinfo.roads.Transformed(P) : null;
            foreach (var wl in tinfo.walkLanes)
            {
                var a = P(new Vector3(wl.x, 0, wl.y));
                var b = P(new Vector3(wl.z, 0, wl.w));
                info.walkLanes.Add(new Vector4(a.x, a.z, b.x, b.z));
            }
            foreach (var l in tinfo.lamps) info.lamps.Add(P(l));
            info.hasWash = tinfo.hasWash;
            info.wash = P(tinfo.wash);
            info.washYaw = tinfo.washYaw - sy;
            foreach (var k in tinfo.keepers)
                info.keepers.Add(new Keeper { pos = P(k.pos), yaw = k.yaw - sy, look = k.look, store = k.store, lines = k.lines });
            info.hasHome = true;
            info.homeSpot = P(tinfo.vanHome);
            info.homeYaw = tinfo.vanHomeYaw - sy;
            // the job itself, on its lot
            lotClip = SiteLotLocal(loc);
            try { BuildSite(loc, rng, root, info); }
            finally { lotClip = null; treeKeepOut.Clear(); }
            info.driveArea = XformRect(tinfo.driveArea, P);
            info.vanHome = info.van;
            info.vanHomeYaw = info.vanYaw;
        }

        // ------------------------------------------------------------------ town pieces for the district
        /// <summary>The seafront south of Coast Road: sand, rocks, a promenade rail and the open sea.</summary>
        static void Coast(Transform root, System.Random rng)
        {
            float z0 = CoastZ - RoadNet.Clear;
            var mb = new MB();
            mb.Box(new Vector3(35f, -0.05f, z0 - 7f), new Vector3(900f, 0.1f, 14f), C("e6d6a8"));
            mb.Box(new Vector3(35f, -0.13f, z0 - 15.5f), new Vector3(900f, 0.1f, 4f), C("c9b98a"));
            for (int i = 0; i < 90; i++)
            {
                float x = DistW - 40f + (float)rng.NextDouble() * (DistE - DistW + 80f), s = 0.3f + (float)rng.NextDouble() * 0.9f;
                mb.Sphere(new Vector3(x, -0.05f, z0 - 9f - (float)rng.NextDouble() * 6f), new Vector3(s * 1.4f, s * 0.7f, s),
                    Mats.Shade(C("6a6a70"), 0.75f + (float)rng.NextDouble() * 0.45f), 4, 6);
            }
            // a low sea wall with a rail along the promenade
            mb.Box(new Vector3(35f, 0.2f, z0 - 0.15f), new Vector3(900f, 0.4f, 0.3f), C("cfc8b8"));
            for (float x = -400f; x < 470f; x += 2.5f)
                mb.Box(new Vector3(x, 0.75f, z0 - 0.15f), new Vector3(0.06f, 0.7f, 0.06f), C("2f8fb0"));
            mb.Box(new Vector3(35f, 1.1f, z0 - 0.15f), new Vector3(900f, 0.07f, 0.07f), C("2f8fb0"));
            // jetties for the boats
            foreach (var jx in new[] { -40f, 75f, 160f })
            {
                mb.Box(new Vector3(jx, 0.15f, z0 - 20f), new Vector3(3f, 0.12f, 34f), C("9a7a58"));
                for (float z = z0 - 4f; z > z0 - 37f; z -= 3f) foreach (var k in new[] { -1.4f, 1.4f })
                    mb.Cylinder(new Vector3(jx + k, -1.2f, z), 1.5f, 0.12f, 0.12f, 6, C("6a5038"));
            }
            var beach = EnvArt.Obj("Beach", mb, root, Vector3.zero, 0, false);
            var bc = beach.AddComponent<BoxCollider>();
            bc.center = new Vector3(35f, -0.05f, z0 - 7f);
            bc.size = new Vector3(900f, 0.1f, 14f);
            var sea = new MB();
            sea.Box(new Vector3(35f, -0.3f, z0 - 414f), new Vector3(1600f, 0.1f, 800f), C("2a6a8a"));
            Mats.MakeObj("Sea", sea.ToMesh("sea"), Mats.Toon(Color.white, null, false, 0.15f, 0.5f, "sea"), root, false);
            // boats bobbing off the jetties
            foreach (var (bx, bz, by) in new[] { (-36f, z0 - 30f, 10f), (79f, z0 - 26f, -20f), (164f, z0 - 33f, 5f), (20f, z0 - 70f, 60f) })
            {
                var boat = new MB();
                boat.Lathe(new[] { new Vector2(0.0f, 0.0f), new Vector2(1.1f, 0.15f), new Vector2(1.3f, 0.7f), new Vector2(1.25f, 0.95f) },
                    14, C("f4f0e8"));
                boat.Box(new Vector3(0, 1.2f, -0.6f), new Vector3(1.4f, 0.7f, 1.6f), C("2f8fb0"));
                EnvArt.Obj("Boat", boat, root, new Vector3(bx, -0.35f, bz), by, false).transform.localScale = new Vector3(1f, 1f, 2.4f);
            }
            Wall(root, new Vector3(35f, 3f, z0 - 0.4f), new Vector3(900f, 6f, 0.6f));
        }
    }
}

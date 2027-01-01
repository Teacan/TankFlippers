using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    // ====================================================================== the town, kept between trips
    // The town (streets, houses, forest, stores, every job site as scenery: 5 million vertices) is always the same, but it was
    // built again on every trip: 2.5 s of frozen picture, and the old meshes stayed in memory. Now it is built once and kept:
    // the next location takes it over (moved so that the job's lot is at the origin), hides the job's own lot and switches the
    // stores between "open" (at the shop) and "scenery" (at a job). Locations without a town leave it switched off.
    public static partial class Locations
    {
        static Transform keep;
        static string keepKey;
        static LocInfo keepInfo;
        static bool keepUsed;
        static readonly List<Rect> keepRooms = new List<Rect>();
        static readonly Dictionary<int, GameObject> keepSites = new Dictionary<int, GameObject>();
        static readonly List<(Light l, float on)> keepLights = new List<(Light, float)>();
        static Interact[] keepStations;
        static readonly List<Renderer> keepLamps = new List<Renderer>();
        /// <summary>How often the town was really built (tests).</summary>
        public static int TownBuilds;

        const int TownSeed = 1996627062; // (what the shop's own Random used to draw for it)
        static readonly Vector3 ShopVan = new Vector3(-6.5f, 0, 9.5f);
        static TMPro.TextMeshPro keepSign;
        static readonly Stack<System.Collections.IEnumerator> work = new Stack<System.Collections.IEnumerator>();
        static int warmAt, warmN, r0, lights0;

        /// <summary>The town stands (its people and the models a job needs may still be missing).</summary>
        public static bool TownReady => keep != null && work.Count == 0;

        /// <summary>Builds the town a few milliseconds at a time (the title screen calls this every frame), then its people and the
        /// models a job needs, so that starting a game and the first trips don't have to wait for them. False = all done.</summary>
        public static bool Warm(float ms)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            if (keep == null) StartKeep(null);
            while (sw.Elapsed.TotalMilliseconds < ms)
            {
                double t0 = sw.Elapsed.TotalMilliseconds;
                string what = work.Count > 0 ? work.Peek().GetType().Name + " " + warmN++ : "model " + warmAt;
                if (work.Count > 0) { if (!KeepStep()) EndKeep(); }
                else if (!WarmModels(warmAt++)) { warmAt--; return false; }
                float took = (float)(sw.Elapsed.TotalMilliseconds - t0);
                if (took > 60f && LoadProf.slow.Count < 60) LoadProf.slow.Add((what, took));
            }
            return true;
        }

        static bool WarmModels(int i)
        {
            if (i < TownView.Walkers)
            {
                TownView.Walker(i, keep);
                if (i == TownView.Walkers - 1) Folk.Release();
                return true;
            }
            i -= TownView.Walkers;
            if (i < keepInfo.keepers.Count)
            {
                TownView.ShopKeeper(i, keepInfo.keepers[i].look, keep);
                Folk.Release();
                return true;
            }
            i -= keepInfo.keepers.Count;
            if (i-- == 0) { NatArt.Init(); return true; }
            if (i < ItemDB.All.Count)
            {
                if (ItemDB.All[i].model != PM.None) PropArt.Get(ItemDB.All[i].model);
                return true;
            }
            i -= ItemDB.All.Count;
            if (i < FishDB.All.Count)
            {
                FishArt.Get(FishDB.All[i]);
                return true;
            }
            return false;
        }

        static void StartKeep(Transform root)
        {
            TownBuilds++;
            keepKey = TownJobs.ToString();
            keep = new GameObject("Town").transform;
            keep.SetParent(root, false);
            warmAt = warmN = 0;
            LoadProf.slow.Clear();
            if (root == null) keep.localPosition = new Vector3(0, -4000f, 0); // (behind the title screen: far below anything it shows)
            keepInfo = new LocInfo { van = ShopVan, vanYaw = 90 };
            keepSites.Clear();
            lights0 = roomLights.Count;
            r0 = roomRects.Count;
            work.Clear();
            work.Push(BuildTown(keep, keepInfo, new System.Random(TownSeed)));
        }

        /// <summary>One step of the town. Always built "live" (with lights and stations): at a job Town() switches them off.</summary>
        static bool KeepStep()
        {
            int sc = scenery, act = activeSite;
            scenery = 0;
            activeSite = 0;
            var off = lotOff;
            lotOff = Vector3.zero;
            try
            {
                while (work.Count > 0)
                {
                    var top = work.Peek();
                    if (!top.MoveNext()) { work.Pop(); continue; }
                    if (top.Current is System.Collections.IEnumerator sub) { work.Push(sub); continue; }
                    return true;
                }
                return false;
            }
            finally
            {
                scenery = sc;
                activeSite = act;
                lotOff = off;
            }
        }

        /// <summary>A location is about to be built: whatever the title screen had not got round to is done now.</summary>
        static void FinishKeep()
        {
            if (keep == null || work.Count == 0) return;
            while (KeepStep()) { }
            EndKeep();
        }

        static void EndKeep()
        {
                keepRooms.Clear();
            keepRooms.AddRange(roomRects.GetRange(r0, roomRects.Count - r0));
            roomRects.RemoveRange(r0, roomRects.Count - r0);
                keepLights.Clear();
            keepLights.AddRange(roomLights.GetRange(lights0, roomLights.Count - lights0));
            roomLights.RemoveRange(lights0, roomLights.Count - lights0);
                keepStations = keep.GetComponentsInChildren<Interact>(true);
            keepLamps.Clear();
                foreach (var r in keep.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name.Contains("Lamp") || r.name.Contains("Chandelier"))
                        keepLamps.Add(r);
                Sight.Learn(keep);
        }

        /// <summary>Puts the town under `root`: the kept one, or a new one the first time.</summary>
        static void Town(Transform root, LocInfo info)
        {
            if (keep != null && keepKey != TownJobs.ToString()) { Object.Destroy(keep.gameObject); keep = null; }
            if (keep == null) { StartKeep(root); FinishKeep(); }
            else keep.SetParent(root, false);
            if (keepSign != null && Meta.I != null)
            {
                keepSign.text = Meta.I.shopName.ToUpper();
                FitSign(keepSign, 2.35f, 0.32f);
            }
            keep.localPosition = Vector3.zero;
            keep.localRotation = Quaternion.identity;
            keep.localScale = Vector3.one;
            keepUsed = true;
            if (SeaCave.I != null) SeaCave.I.Painted(); // (no job in there, or none yet)
            if (!keep.gameObject.activeSelf) keep.gameObject.SetActive(true);
            // what the town adds to a location
            var k = keepInfo;
            info.town = true;
            info.roads = k.roads;
            info.driveArea = k.driveArea;
            info.repairDesk = k.repairDesk;
            info.glassPreview = k.glassPreview;
            info.tankCounter = k.tankCounter;
            info.buildBay = k.buildBay;
            info.glassBay = k.glassBay;
            info.storeSlots.AddRange(k.storeSlots);
            info.storeTanks.AddRange(k.storeTanks);
            info.keepers.AddRange(k.keepers);
            info.pens.AddRange(k.pens);
            info.walkLanes.AddRange(k.walkLanes);
            info.lamps.AddRange(k.lamps);
            info.hasWash = k.hasWash;
            info.wash = k.wash;
            info.washYaw = k.washYaw;
            roomRects.AddRange(keepRooms);
            // open for business, or just scenery round a job
            bool live = !Scenic;
            foreach (var s in keepSites) if (s.Value != null && s.Value.activeSelf != (s.Key != activeSite))
                s.Value.SetActive(s.Key != activeSite);
            foreach (var it in keepStations) if (it != null) it.enabled = live;
            foreach (var (l, on) in keepLights) if (l != null) { l.gameObject.SetActive(live); l.intensity = on; }
            if (live) roomLights.AddRange(keepLights);
            foreach (var r in keepLamps) if (r != null) r.SetPropertyBlock(null); // (the shop's switch may have dimmed them)
        }

        /// <summary>The location is about to be torn down: the town and its people step aside first.</summary>
        public static void ReleaseTown(bool leaving)
        {
            keepUsed = false;
            Folk.Release();
            if (keep == null) return;
            keep.SetParent(null, false);
            if (leaving) keep.gameObject.SetActive(false);
        }

        /// <summary>After a build: nobody took the town over (the lake, the villa by night).</summary>
        static void HideTown()
        {
            if (keep != null && !keepUsed && keep.gameObject.activeSelf) keep.gameObject.SetActive(false);
        }
    }

    /// <summary>The town's walkers and shopkeepers, kept between trips as well (29 figures, 15 ms each to build).</summary>
    public static class Folk
    {
        static readonly Dictionary<string, CharRig> all = new Dictionary<string, CharRig>();
        static Transform bench;

        /// <summary>The figure `key` under `parent`, built the first time.</summary>
        public static CharRig Get(string key, Transform parent, System.Func<Transform, CharRig> build)
        {
            if (all.TryGetValue(key, out var rig) && rig != null)
            {
                var t = rig.transform;
                t.SetParent(parent, false);
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                rig.emote = 0;
                rig.emoteT = 0;
                rig.expr = 0;
                rig.speed = 0;
                rig.hasLook = false;
                rig.react = -1;
                if (!rig.gameObject.activeSelf) rig.gameObject.SetActive(true);
                return rig;
            }
            return all[key] = build(parent);
        }

        public static void Release()
        {
            if (all.Count == 0) return;
            if (bench == null) { bench = new GameObject("Folk").transform; bench.gameObject.SetActive(false); }
            foreach (var r in all.Values) if (r != null) r.transform.SetParent(bench, false);
        }
    }
}

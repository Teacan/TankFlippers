using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>The town around the shop (location 0; its map: TownPlan.cs, its ground: Relief.cs). Three stores you can walk or drive
    /// to: Reef &amp; Ripple (fish and decor), Sparky's Spares (equipment, spare parts, repairs) and Glass Act (tanks, custom-built to
    /// order). Built deterministically on every peer.</summary>
    public static partial class Locations
    {
        // stores that were moved along their street: their lot as drawn, and how far
        static readonly Rect SparkyLot = MM(-71, 20, -41, 46), GlassLot = MM(97, -19, 133, 12.6f), GasLot = MM(101, 21, 129, 47);
        static readonly Vector3 SparkyOff = new Vector3(-30f, 0, 0), GlassOff = new Vector3(31f, 0, 0), GasOff = new Vector3(31f, 0, 0);

        public const int StoreFish = 0, StoreElectro = 1, StoreGlass = 2, StoreScales = 3, StoreNursery = 4;

        static Dictionary<int, MB> townChunks;
        static Transform townSolids;
        static BoxMap taken;          // footprints of lots and anything big (no building or tree goes there)
        static BoxMap keepFree;       // driveways and store fronts (no lamps, bins or trees on the sidewalk there)
        static readonly Color32 White = new Color32(255, 255, 255, 255);

        static MB Chunk(Vector3 p)
        {
            int key = Mathf.FloorToInt((p.x + 816f) / 48f) * 1000 + Mathf.FloorToInt((p.z + 816f) / 48f);
            if (!townChunks.TryGetValue(key, out var mb)) { mb = new MB(); townChunks[key] = mb; }
            return mb;
        }

        /// <summary>The small plants of 32 x 32 m. They are most of the town's triangles, so they have meshes of their own: bushes, a
        /// coarse copy of them for the distance, and what is only knee-high and isn't drawn from far away at all (Sight, Detail).</summary>
        public sealed class Greens
        {
            public readonly MB bush = new MB { keepFlush = true }, far = new MB { keepFlush = true }, low = new MB { keepFlush = true };
        }

        static Dictionary<int, Greens> townGreens;
        const float GreenCell = 32f;

        static Greens Plot(Vector3 p)
        {
            int key = Mathf.FloorToInt((p.x + 816f) / GreenCell) * 1000 + Mathf.FloorToInt((p.z + 816f) / GreenCell);
            if (!townGreens.TryGetValue(key, out var g)) townGreens[key] = g = new Greens();
            return g;
        }

        static void PlantOut(Transform root)
        {
            void One(string name, MB mb, byte lod, float size)
            {
                if (mb.VertCount == 0) return;
                var go = EnvArt.Obj(name, mb, root, Vector3.zero, 0, false);
                var d = go.AddComponent<Detail>();
                d.lod = lod;
                d.size = size;
                if (lod != Detail.Near) go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var g in townGreens.Values)
            {
                One("Bushes", g.bush, Detail.Near, 1.3f);
                One("BushesFar", g.far, Detail.Far, 1.3f);
                One("Undergrowth", g.low, 0, 0.27f);
            }
            townGreens = null;
        }

        /// <summary>Added to everything Put / Solid place: the lot being built was moved.</summary>
        static Vector3 lotOff;

        /// <summary>Builds one lot (written round its original spot) somewhere else: moves what it builds under the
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

        /// <summary>A parked car (two random numbers: style, then colour), its wheels on the slope.</summary>
        static void ParkedCar(Vector3 pos, float yaw, System.Random rng)
        {
            int st = rng.Next(4), col = rng.Next(TownArt.CarColors.Length);
            CarArt.Park(townSolids, CarArt.Full(st, col), pos + lotOff, Lay(pos.x + lotOff.x, pos.z + lotOff.z, yaw));
            Solid(pos + Vector3.up * CarArt.Height(st) * 0.5f, new Vector3(1.8f, CarArt.Height(st), CarArt.Length(st)), yaw);
        }

        /// <summary>Does nothing stand here, and is it no street?</summary>
        static bool Free(in Box2 r) => StreetGap(r.c.x, r.c.y) > r.Radius * 0.8f && !taken.Hits(r);

        static bool Clear(Vector3 p) => !keepFree.Contains(p.x, p.z);

        static Rect Shift(Rect r, Vector3 by) => new Rect(r.x + by.x, r.y + by.z, r.width, r.height);

        static Vector3 V(float x, float z) => new Vector3(x, 0, z);
        static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        // ================================================================== the town
        /// <summary>In small steps (TownKeep.cs runs them: over many frames behind the title screen, or all at once).</summary>
        static System.Collections.IEnumerator BuildTown(Transform root, LocInfo info, System.Random rng)
        {
            info.town = true;
            townChunks = new Dictionary<int, MB>();
            townGreens = new Dictionary<int, Greens>();
            taken = new BoxMap();
            keepFree = new BoxMap();
            Plan();
            yield return null;
            // (its rock is cut on other cores while the town goes up)
            if (TownJobs)
            {
                SiteFrame(18, out var gate, out _);
                SeaCave.Begin(root, gate);
            }
            LandMats();
            yield return null;
            LandPrep();
            lotOff = Vector3.zero;
            LoadProf.Mark("land");
            townSolids = new GameObject("TownSolids").transform;
            townSolids.SetParent(root, false);
            yield return null;
            Color grassA = H("6fc05a"), grassB = H("58a848");
            // the job sites' lots: their own lawns fill the holes
            var lots = SiteLots();
            if (TownJobs)
            {
                // (the mountain stands on the town's own grass; only its rooms are cut out)
                SiteFrame(18, out var gate, out _);
                lots.Remove(SiteLotTown(18));
                lots.Add(MM(gate.x - 62f, gate.z + 3f, gate.x + 57f, gate.z + 105f));
            }
            yield return TownGround(root, lots);
            LoadProf.Mark("ground");
            info.driveArea = Rect.MinMaxRect(MapX0 + 40f, -386f, MapX1 - 60f, 420f);
            Limits(root);
            SpokenFor(taken, keepFree);
            var net = info.roads = Plan();
            Streets(root, info, net, rng);
            yield return null;
            StreetCollider(root, net);
            LoadProf.Mark("streets");
            yield return null;
            yield return Coast(root, new System.Random(rng.Next()));
            yield return Nursery(root, info);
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
            OnTerrace(root, info, GasOff, t => GasStation(t, info, rng));
            LoadProf.Mark("gas");
            yield return null;
            yield return Buildings(root, new System.Random(rng.Next()));
            LoadProf.Mark("buildings");
            yield return null;
            StreetFurniture(root, net, rng);
            LoadProf.Mark("furniture");
            yield return null;
            yield return TownFences(root);
            LoadProf.Mark("fences");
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
            PlantOut(root);
            bundled = Bundle.Join(root, "Hedge", 32f);
            LoadProf.Mark("chunks");
            yield return null;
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
        static readonly string[] FlatWalls = { "dcc39c", "c98f6e", "a6bccb", "d8b296", "adc4a2", "e2d2a8", "b9a6c4", "b06e58", "8db2b8",
            "d8ccb8" };

    }
}

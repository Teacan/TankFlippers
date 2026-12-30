using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Procedural meshes for decor, plants, equipment and misc props. Origin = bottom centre, +Z = front.</summary>
    public static partial class PropArt
    {
        static readonly Dictionary<PM, Mesh> cache = new Dictionary<PM, Mesh>();
        static readonly Dictionary<PM, Mesh> brokenCache = new Dictionary<PM, Mesh>();

        static Color32 C(string h) => Mats.C32(h);
        static Color32 G(string h) => Mats.Glow(Mats.C32(h));

        public static Mesh Get(PM m, bool broken = false)
        {
            var c = broken ? brokenCache : cache;
            if (c.TryGetValue(m, out var mesh)) return mesh;
            if (CareArt.Is(m)) return c[m] = CareArt.Tray(m, 6);
            if (RoomItems.Is(m)) return c[m] = m < PM.R_Persian ? BlendArt.Mesh(m.ToString()) : PictureArt.Build(m);
            if (IsBlend(m))
                return c[m] = broken ? Burnt(BlendArt.Mesh(m.ToString())) : BlendArt.Mesh(m == PM.CritterBox ? "TCarrier" : m.ToString());
            // art from the Pandazole pack, if this PC has it imported (Tank Flippers > Import Pandazole Decor):
            // fitted to the procedural model's bounds, so colliders and dirt match players without it
            if (!broken && Application.isPlaying)
            {
                var ext = Resources.Load<Mesh>("PackArt/Props/" + m);
                if (ext == null) ext = Resources.Load<Mesh>("Pandazole/" + m);
                if (ext != null)
                {
                    c[m] = ext;
                    external.Add(m);
                    return ext;
                }
            }
            var mb = new MB();
            Build(mb, m, broken);
            mesh = mb.ToMesh(m.ToString() + (broken ? "_broken" : ""));
            c[m] = mesh;
            return mesh;
        }

        /// <summary>A model from Blender (terrariums): it has the enum's name in Resources/Terra.</summary>
        public static bool IsBlend(PM m) => m >= PM.TCorkTunnel && m <= PM.CritterBox || m == PM.TCritterMix || m == PM.TPoolPump
            || m == PM.TRiverPump || m >= PM.TSipBowl && m <= PM.TDustpan || m >= PM.VetCase && m <= PM.VetGel || IsNatural(m);
        /// <summary>A piece of an aquascape: real textures (NatArt) instead of flat colours, and a hull of its own to touch.</summary>
        public static bool IsNatural(PM m) => m >= PM.S_ZenStones && m <= PM.S_MMiniChristmas || m >= PM.S_Waterfall && m <= PM.S_GiantPad;

        /// <summary>What a prop's model is drawn with. `dry` = nothing on it moves (on a shelf, in a picture, behind the glass of a
        /// terrarium).</summary>
        public static Material Mat(PM m, bool dry = false) => IsNatural(m)
            ? dry || ItemDB.ByModel(m)?.land == true ? NatArt.Still : NatArt.Mat
            : RoomItems.IsPicture(m) || RoomItems.IsRug(m) ? PictureArt.Mat
            : PropView.IsPlant(m) ? Mats.VertexCullOff
            : Mats.Vertex;

        /// <summary>Broken gear: sooty at the top, dull all over, and nothing on it glows.</summary>
        static Mesh Burnt(Mesh src)
        {
            var m = Object.Instantiate(src);
            m.name = src.name + "_broken";
            var v = m.vertices;
            var c = m.colors32;
            var b = m.bounds;
            for (int i = 0; i < c.Length; i++)
            {
                float n = Tex.Fbm(v[i].x * 28f + 3f, v[i].y * 28f + v[i].z * 21f, 5, 3),
                    k = Mathf.Lerp(0.72f, 0.16f,
                        Mathf.Clamp01((n - 0.42f) * 5f + (v[i].y - b.center.y) / Mathf.Max(0.02f, b.size.y) * 0.8f));
                c[i] = new Color32((byte)(c[i].r * k), (byte)(c[i].g * k * 0.96f), (byte)(c[i].b * k * 0.92f), 255);
            }
            m.colors32 = c;
            return m;
        }

        static int FloorOf(PM m) => m >= PM.FAquaSand && m <= PM.FBlackEarth ? m - PM.FAquaSand + FloorArt.AquaSand
            : m >= PM.TFCoco && m <= PM.TFLeca ? m - PM.TFCoco + FloorArt.Land
            : m >= PM.FloorCoral ? m - PM.FloorCoral + FloorArt.Coral
            : m - PM.GravelRiver;

        static void Build(MB mb, PM m, bool broken)
        {
            if (Shelves.IsBox(m) || Shelves.IsShelf(m)) { ShelfArt.Build(mb, m); return; }
            if (m >= PM.DexGuppy && m <= PM.DexHelix) { BuildDex(mb, m); return; }
            var rng = new System.Random((int)m * 977 + 3);
            if (m == PM.EggNest) { BuildEggNest(mb, rng); return; }
            if (m == PM.Incubator) { BuildIncubator(mb); return; }
            switch (m)
            {
                // ===================================================== equipment
                case PM.FilterHOB: BuildFilterHOB(mb, broken, rng); break;
                case PM.FilterCanister: BuildFilterCanister(mb, broken, rng); break;
                case PM.FilterTurbo: BuildFilterTurbo(mb, broken, rng); break;
                case PM.HeaterBasic:
                case PM.HeaterSmart:
                case PM.HeaterTitan: BuildHeater(mb, m, broken); break;
                case PM.LightBar:
                case PM.LightSpectrum:
                case PM.LightReef: BuildLightBar(mb, m, broken); break;
                case PM.AirPump:
                case PM.AirPumpSilent: BuildAirPump(mb, m, broken, rng); break;
                case PM.Skimmer: BuildSkimmer(mb, broken); break;

                case PM.PondFilter:
                case PM.PondFilterUV: PondFilter(mb, m == PM.PondFilterUV, broken, rng); break;
                case PM.PondAirPump:
                case PM.PondAirPumpPro: PondAirPump(mb, m == PM.PondAirPumpPro, broken, rng); break;

                // ===================================================== plants
                case PM.JavaFern: Plant(mb, rng, 9, 0.16f, 0.025f, C("2f7d32"), C("7cc95a"), 0.55f, 1); break;
                case PM.Anubias: Plant(mb, rng, 7, 0.1f, 0.045f, C("1f5c2a"), C("3f9a4a"), 0.85f, 2); break;
                case PM.AmazonSword: Plant(mb, rng, 12, 0.24f, 0.04f, C("2e8a3a"), C("8fd65a"), 0.35f, 1); break;
                case PM.Vallisneria: Plant(mb, rng, 14, 0.34f, 0.012f, C("3a8a2a"), C("9be060"), 0.15f, 0); break;
                case PM.Kelp: Plant(mb, rng, 8, 0.42f, 0.03f, C("6a5a1a"), C("b8a040"), 0.12f, 3); break;
                case PM.RedLudwigia: BuildRedLudwigia(mb, rng); break;
                case PM.MossBall:
                    Fuzzy(mb, new Vector3(0, 0.035f, 0), 0.038f, C("2f6b26"), C("5fae3a"), rng, 0.8f);
                    break;
                case PM.CarpetGrass: BuildCarpetGrass(mb, rng); break;
                case PM.PlasticPlant:
                    Plant(mb, rng, 8, 0.18f, 0.03f, C("10c040"), C("60ff60"), 0.4f, 1);
                    mb.Cylinder(Vector3.zero, 0.02f, 0.035f, 0.03f, 10, C("ff40a0"));
                    break;
                case PM.CactusPlant: BuildCactusPlant(mb); break;
                case PM.SeaFan:
                {
                    Color32 a = C("7a2fb0"), b2 = C("d080ff");
                    Branch(mb, Vector3.zero, Vector3.up, 0.12f, 0.008f, 4, rng, a, b2, true);
                    break;
                }
                case PM.Staghorn:
                    Branch(mb, Vector3.zero, Vector3.up, 0.1f, 0.016f, 4, rng, C("e0608a"), C("ffb0c8"), false);
                    break;
                case PM.BrainCoral: BuildBrainCoral(mb); break;
                case PM.Anemone: BuildAnemone(mb, rng); break;
                case PM.MushroomCoral: BuildMushroomCoral(mb); break;

                // ===================================================== rocks / wood
                case PM.LavaRock: Rock(mb, Vector3.zero, new Vector3(0.12f, 0.08f, 0.1f), C("4a3a3a"), C("2a2020"), rng, 0.35f); break;
                case PM.LiveRock:
                    Rock(mb, Vector3.zero, new Vector3(0.14f, 0.09f, 0.12f), C("b07a6a"), C("6a4a5a"), rng, 0.3f);
                    for (int i = 0; i < 6; i++)
                        mb.Sphere(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.12f, 0.07f, ((float)rng.NextDouble() - 0.5f) * 0.1f),
                            0.01f, G("ff60a0"), 4, 6);
                    break;
                case PM.RiverStone: BuildRiverStone(mb, rng); break;
                case PM.SlateStack: BuildSlateStack(mb, rng); break;
                case PM.ArchRock: BuildArchRock(mb, rng); break;
                case PM.Driftwood:
                case PM.Spiderwood: BuildDriftwood(mb, m, rng); break;

                // ===================================================== ornaments
                case PM.Castle: BuildCastle(mb); break;
                case PM.ShipWreck: BuildShipwreck(mb); break;
                case PM.TreasureChest: BuildTreasureChest(mb, rng); break;
                case PM.Diver: BuildDiver(mb); break;
                case PM.Skull: BuildSkull(mb); break;
                case PM.RubberDuck: BuildRubberDuck(mb); break;
                case PM.Toilet: BuildToilet(mb); break;
                case PM.PineappleHouse: BuildPineappleHouse(mb); break;
                case PM.Moai: BuildMoai(mb); break;
                case PM.Gnome: BuildGnome(mb); break;
                case PM.Columns: BuildColumns(mb); break;
                case PM.Lighthouse: BuildLighthouse(mb); break;
                case PM.Volcano: BuildVolcano(mb, rng); break;
                case PM.TinySofa: BuildTinySofa(mb); break;
                case PM.DoNotTapSign: BuildDoNotTapSign(mb); break;
                case PM.GoldStatue: BuildGoldStatue(mb); break;
                case PM.UFO: BuildUfo(mb); break;
                case PM.SunkenCar: BuildSunkenCar(mb); break;
                case PM.Bathtub: BuildBathtub(mb); break;
                case PM.GameConsole: BuildGameConsole(mb); break;
                case PM.Tombstone: BuildTombstone(mb); break;
                case PM.CreepyDoll: BuildCreepyDoll(mb); break;

                // ===================================================== misc
                case PM.Boot: BuildBoot(mb); break;
                case PM.SodaCan:
                {
                    mb.Cylinder(new Vector3(0, 0, 0), 0.12f, 0.033f, 0.033f, 12, C("e0302a"));
                    mb.Cylinder(new Vector3(0, 0.04f, 0), 0.035f, 0.0335f, 0.0335f, 12, C("f4f4f4"), false);
                    mb.Disc(new Vector3(0, 0.1201f, 0), 0.028f, 12, Vector3.up, C("c0c0c8"));
                    break;
                }
                case PM.Sock:
                {
                    var path = new List<Vector3> { new Vector3(0, 0.02f, -0.1f), new Vector3(0, 0.025f, 0),
                        new Vector3(0.02f, 0.03f, 0.08f), new Vector3(0.06f, 0.03f, 0.12f) };
                    mb.Tube(path, new List<float> { 0.03f, 0.03f, 0.03f, 0.028f }, 8, C("f0f0f0"), true,
                        new List<Color32> { C("e04060"), C("f0f0f0"), C("f0f0f0"), C("e04060") });
                    break;
                }
                case PM.TankBox:
                {
                    mb.Box(new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.45f), C("b08850"));
                    mb.Box(new Vector3(0, 0.3f, 0.226f), new Vector3(0.5f, 0.3f, 0.002f), C("f4f4f4"));
                    mb.Box(new Vector3(0, 0.33f, 0.228f), new Vector3(0.32f, 0.14f, 0.002f), C("40a8e0"));
                    mb.Box(new Vector3(0, 0.601f, 0), new Vector3(0.9f, 0.002f, 0.08f), C("d8c070"));
                    break;
                }
                case PM.Package: BuildPackage(mb); break;
                case PM.Bucket: BuildBucket(mb); break;
                case PM.GravelRiver: case PM.GravelSand: case PM.GravelBlack:
                case PM.GravelNeon: case PM.GravelWhite: case PM.GravelSoil:
                case PM.FloorCoral: case PM.FloorCobbles: case PM.FloorRedSand: case PM.FloorLava: case PM.FloorLitter:
                case PM.FloorShells: case PM.FloorSlate:
                case PM.FloorBark: case PM.FloorMarbles: case PM.FloorZen: case PM.FloorGlacier: case PM.FloorGold:
                case PM.TFCoco: case PM.TFDesert: case PM.TFForest: case PM.TFCork: case PM.TFMud: case PM.TFBeech: case PM.TFLeca:
                case PM.FAquaSand: case PM.FGardenSand: case PM.FAquaSoil: case PM.FBrook: case PM.FBlackEarth: BuildGravelBag(mb,
                    m); break;
                case PM.FloorMoss: case PM.FloorGrass: case PM.FloorClover: case PM.FloorSeagrass: case PM.TFSphagnum: case PM.TFCarpet:
                case PM.TFPaper: BuildSoftFloorSample(mb, m); break;
                case PM.FloorTiles: case PM.FloorPlanks: BuildFloorSample(mb, m); break;
                case PM.BackClear: case PM.BackOcean: case PM.BackRocks: case PM.BackMidnight: case PM.BackJungle: case PM.BackSpace:
                case PM.BackSlate: case PM.BackBasalt:
                case PM.BackCanyon: case PM.BackLava: case PM.BackRoots: case PM.BackForest: case PM.BackBranches: case PM.BackBamboo:
                case PM.BackMoss: case PM.BackPlants:
                case PM.BackGrass: case PM.BackWaterfall: case PM.BackSandFall: case PM.BackReef: case PM.BackKelp: case PM.BackMangrove:
                case PM.BackTemple: case PM.BackWreck: case PM.BackIce: BuildBackdropPanel(mb, m); break;
                case PM.TWCork: case PM.TWTreeFern: case PM.TWBurrow: case PM.TWLedges: case PM.TWFig: case PM.TWJungle: case PM.TWCoco:
                case PM.TWLost: case PM.TWTermite: case PM.TWPueblo: case PM.TPDesert: case PM.TPRainforest: case PM.TPSavanna:
                    mb.keepFlush = true;
                    BackArt.Sample(mb, m - PM.TWCork + BackArt.Land);
                    break;
                case PM.WLightScreen: case PM.WTealFilm: case PM.WBlackFilm:
                    mb.keepFlush = true;
                    BackArt.Sample(mb, m - PM.WLightScreen + BackArt.LightScreen);
                    break;
                case PM.TableCase: BuildTableCase(mb); break;
                case PM.CleanTable: BuildCleanTable(mb); break;
                case PM.Creation:
                    mb.Sphere(new Vector3(0, 0.05f, 0), 0.05f, C("8a8a8a"), 6, 8); // placeholder until the parts arrive
                    break;
                case PM.SaltBag:
                {
                    mb.RoundBox(new Vector3(0, 0.12f, 0), new Vector3(0.22f, 0.24f, 0.09f), 0.04f, C("f4f8ff"), 2);
                    mb.Box(new Vector3(0, 0.15f, 0.046f), new Vector3(0.16f, 0.06f, 0.002f), C("2a80d0"));
                    mb.Box(new Vector3(0, 0.07f, 0.046f), new Vector3(0.1f, 0.03f, 0.002f), C("ffd030"));
                    break;
                }
                case PM.NewPart:
                {
                    mb.RoundBox(new Vector3(0, 0.04f, 0), new Vector3(0.16f, 0.08f, 0.12f), 0.01f, C("d03030"), 1);
                    mb.Torus(new Vector3(0, 0.09f, 0), 0.03f, 0.008f, 12, 6, C("c0c0c8"));
                    break;
                }
                case PM.BrokenPart:
                {
                    mb.RoundBox(new Vector3(0, 0.04f, 0), new Vector3(0.12f, 0.08f, 0.1f), 0.01f, C("5a5a5a"), 1);
                    Cracks(mb, new Vector3(0, 0.04f, 0.051f), rng);
                    break;
                }
                case PM.FishBag:
                {
                    mb.Sphere(new Vector3(0, 0.08f, 0), new Vector3(0.08f, 0.09f, 0.08f), 8, 12, C("d0f0ff"));
                    mb.Cone(new Vector3(0, 0.15f, 0), 0.06f, 0.03f, 8, C("d0f0ff"));
                    mb.Torus(new Vector3(0, 0.17f, 0), 0.012f, 0.004f, 8, 4, C("ffd020"));
                    break;
                }
                // ===================================================== crystals, minerals, shells, corals, rocks
                case PM.Geode: BuildGeode(mb, rng); break;
                case PM.CrystalCluster: BuildCrystalCluster(mb, rng); break;
                case PM.QuartzSpire: BuildQuartzSpire(mb, rng); break;
                case PM.MineralRock: BuildMineralRock(mb, rng); break;
                case PM.ClamShell: BuildClamShell(mb); break;
                case PM.Conch: BuildConch(mb); break;
                case PM.Scallops: BuildScallops(mb); break;
                case PM.Starfish: BuildStarfish(mb); break;
                case PM.TableCoral: BuildTableCoral(mb, rng); break;
                case PM.TubeCoral: BuildTubeCoral(mb, rng); break;
                case PM.PillarRocks: BuildPillarRocks(mb, rng); break;
                case PM.MossyBoulder: BuildMossyBoulder(mb, rng); break;
                case PM.WhaleBones: BuildWhaleBones(mb); break;
                // same families, recoloured (the Pandazole importer gives each its own model)
                case PM.PlateCoral:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.TableCoral, broken);
                    Hue(mb, s0, 0.93f, 1.1f);
                    break;
                }
                case PM.FingerCoral:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.TubeCoral, broken);
                    Hue(mb, s0, 0.72f, 1f);
                    break;
                }
                case PM.GemNode:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.CrystalCluster, broken);
                    Hue(mb, s0, 0.3f, 1f);
                    break;
                }
                case PM.CrystalShard:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.QuartzSpire, broken);
                    Hue(mb, s0, 0.9f, 1.25f);
                    break;
                }
                case PM.CopperNode:
                {
                    int s0 = mb.VertCount;
                    Build(mb, PM.MineralRock, broken);
                    Hue(mb, s0, 0.45f, 1.1f);
                    break;
                }
                case PM.Sandstone:
                    Rock(mb, Vector3.zero, new Vector3(0.14f, 0.075f, 0.11f), C("d8a868"), C("b07a48"), rng, 0.3f);
                    Rock(mb, new Vector3(0.06f, 0, 0.03f), new Vector3(0.06f, 0.04f, 0.05f), C("e0b47a"), C("b88450"), rng, 0.35f);
                    break;
                case PM.BeastSkull: BuildBeastSkull(mb, broken); break;
                // ===================================================== ocean decor (sizes match the baked "Ocean Assets" models)
                case PM.PirateShip: BuildPirateShip(mb); break;
                case PM.Submarine: BuildSubmarine(mb); break;
                case PM.SeaMine: BuildSeaMine(mb); break;
                case PM.SeaBase: BuildSeaBase(mb); break;
                case PM.OldChest: BuildOldChest(mb, broken, rng); break;
                case PM.Rowboat: BuildRowboat(mb); break;
                case PM.Buoy: BuildBuoy(mb); break;
                case PM.ReefCoral: BuildReefCoral(mb, rng); break;
                case PM.CoralSprig:
                    Branch(mb, Vector3.zero, Vector3.up, 0.05f, 0.012f, 3, rng, C("ff7a4a"), C("ffd0a0"), false);
                    Branch(mb, new Vector3(0.035f, 0, 0.02f), new Vector3(0.4f, 1f, 0.2f).normalized, 0.04f, 0.01f, 3, rng, C("ff7a4a"),
                        C("ffd0a0"), false);
                    break;
                case PM.SeaGrass: Plant(mb, rng, 16, 0.24f, 0.016f, C("2f7a3a"), C("8fd870"), 0.2f, 0); break;
                default:
                    mb.RoundBox(new Vector3(0, 0.05f, 0), new Vector3(0.1f, 0.1f, 0.1f), 0.02f, C("ff00ff"), 1);
                    break;
            }
        }

        // ------------------------------------------------------------------ helpers
        /// <summary>Recolours the vertices from `s0` on: hue moved to `hue` (0..1, &lt; 0 keeps it), value scaled; the glow
        /// flag (alpha) stays.</summary>
        static void Hue(MB mb, int s0, float hue, float val)
        {
            for (int i = s0; i < mb.C.Count; i++)
            {
                var c = mb.C[i];
                Color.RGBToHSV(c, out float h, out float s, out float v);
                if (hue >= 0 && s > 0.12f) h = Mathf.Repeat(hue + (h - 0.5f) * 0.15f, 1f);
                var o = (Color32)Color.HSVToRGB(h, s, Mathf.Clamp01(v * val));
                o.a = c.a;
                mb.C[i] = o;
            }
        }

        /// <summary>A six-sided crystal from `b` along `dir`: a faceted prism with a pointed tip.</summary>
        static void Crystal(MB mb, Vector3 b, Vector3 dir, float len, float r, Color32 body, Color32 tip)
        {
            mb.Push(b, Quaternion.FromToRotation(Vector3.up, dir.normalized));
            float h = len * 0.72f;
            mb.Cylinder(Vector3.zero, h, r * 0.86f, r, 6, body, false);
            mb.Cylinder(new Vector3(0, h, 0), len - h, r, 0.0001f, 6, tip, false);
            mb.Pop();
        }

        /// <summary>A ribbed fan shell, hinge at `hinge`, opening towards +z (`w` wide, `l` long, `depth` bowl), both
        /// sides drawn. `upper` turns the bowl over (the lid of a clam).</summary>
        static void Shell(MB mb, Vector3 hinge, Quaternion rot, float w, float l, float depth, int ribs, Color32 c0, Color32 c1, bool upper)
        {
            const int nu = 26, nv = 9;
            mb.Push(hinge, rot);
            var P = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu * 2f - 1f, v = j / (float)nv;
                    float a = u * 1.15f;
                    float rr = v * (0.25f + 0.75f * Mathf.Sqrt(Mathf.Max(0, 1f - u * u * 0.3f)));
                    float x = Mathf.Sin(a) * rr * w, z = Mathf.Cos(a) * rr * l;
                    float bowl = Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI * 0.85f) * (1f - u * u * 0.6f) * depth;
                    float rib = Mathf.Abs(Mathf.Sin(u * ribs * Mathf.PI * 0.5f)) * 0.004f * v * (l / 0.1f);
                    float y = -(bowl + rib);
                    if (upper) y = -y;
                    P[i, j] = new Vector3(x, y, z);
                }
            for (int side = 0; side < 2; side++)
            {
                int s0 = mb.VertCount;
                for (int i = 0; i <= nu; i++)
                    for (int j = 0; j <= nv; j++)
                    {
                        var du = P[Mathf.Min(i + 1, nu), j] - P[Mathf.Max(i - 1, 0), j];
                        var dv = P[i, Mathf.Min(j + 1, nv)] - P[i, Mathf.Max(j - 1, 0)];
                        var n = Vector3.Cross(dv, du).normalized;
                        if (upper) n = -n;
                        if (side == 1) n = -n;
                        float stripe = Mathf.Abs(Mathf.Sin((i / (float)nu * 2f - 1f) * ribs * Mathf.PI * 0.5f));
                        var c = side == 1 ? C("f4ece4") : Color32.Lerp(c0, c1, stripe * 0.7f + (j % 3 == 0 ? 0.25f : 0f));
                        mb.Vert(P[i, j], n, new Vector2(i / (float)nu, j / (float)nv), c);
                    }
                for (int i = 0; i < nu; i++)
                    for (int j = 0; j < nv; j++)
                    {
                        int a = s0 + i * (nv + 1) + j, b = a + nv + 1;
                        bool flip = (side == 1) != upper;
                        if (!flip) mb.Quad(a, a + 1, b + 1, b); else mb.Quad(a, b, b + 1, a + 1);
                    }
            }
            mb.Pop();
        }

        public static void Leaf(MB mb, Vector3 b, Vector3 dir, float len, float wid, Color32 c)
        {
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            var outl = new List<Vector3>();
            int n = 10;
            for (int i = 0; i <= n; i++)
            {
                float a = (float)i / n * Mathf.PI * 2;
                float along = (1 - Mathf.Cos(a)) * 0.5f;
                float w = Mathf.Sin(a) * wid * Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI) * 1.2f;
                // droop
                Vector3 p = b + dir * along * len + side * w + Vector3.down * along * along * len * 0.25f;
                outl.Add(p);
            }
            mb.FlatFan(outl, b + dir * len * 0.45f + Vector3.down * len * 0.05f, Mats.Shade(c, 0.8f), c, Vector3.Cross(dir, side));
        }

        static void Plant(MB mb, System.Random rng, int leaves, float len, float wid, Color32 dark, Color32 light, float spread, int style)
        {
            // little root clump
            mb.Sphere(new Vector3(0, 0.005f, 0), new Vector3(0.03f, 0.012f, 0.03f), 5, 8, Mats.Shade(dark, 0.7f));
            for (int i = 0; i < leaves; i++)
            {
                float a = (float)i / leaves * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
                float l = len * (0.6f + (float)rng.NextDouble() * 0.5f);
                Vector3 dir = new Vector3(Mathf.Cos(a) * spread, 1f, Mathf.Sin(a) * spread).normalized;
                Color32 c = Color32.Lerp(dark, light, (float)rng.NextDouble());
                if (style == 0 || style == 3)
                {
                    // ribbon blade
                    var a1 = new List<Vector3>();
                    var b1 = new List<Vector3>();
                    var ca = new List<Color32>();
                    var cb = new List<Color32>();
                    Vector3 side = Vector3.Cross(dir, Vector3.up);
                    if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                    side.Normalize();
                    float bend = ((float)rng.NextDouble() - 0.5f) * 0.6f;
                    for (int k = 0; k <= 8; k++)
                    {
                        float t = k / 8f;
                        Vector3 p = new Vector3(Mathf.Cos(a) * 0.01f, 0, Mathf.Sin(a) * 0.01f) + dir * t * l
                            + side * Mathf.Sin(t * 3f) * bend * l * 0.2f + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * t * t * l * 0.25f;
                        float w = wid * (style == 3 ? (0.8f + 0.4f * Mathf.Sin(t * 9f)) : (1 - t * 0.7f));
                        a1.Add(p - side * w * 0.5f);
                        b1.Add(p + side * w * 0.5f);
                        ca.Add(Color32.Lerp(dark, c, t));
                        cb.Add(Color32.Lerp(dark, c, t));
                    }
                    mb.Strip(a1, b1, ca, cb);
                }
                else
                {
                    // stem + leaf
                    Vector3 tip = dir * l * 0.45f;
                    mb.Tube(new List<Vector3> { Vector3.zero, tip * 0.5f + Vector3.up * 0.01f, tip },
                        new List<float> { 0.003f, 0.0025f, 0.002f }, 4, dark, false);
                    Leaf(mb, tip, (dir + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.6f).normalized, l * 0.6f, wid, c);
                }
            }
        }

        static void Branch(MB mb, Vector3 b, Vector3 dir, float len, float r, int depth, System.Random rng, Color32 c0, Color32 c1,
            bool flat)
        {
            if (depth <= 0 || len < 0.01f) return;
            Vector3 e = b + dir * len;
            mb.Tube(new List<Vector3> { b, Vector3.Lerp(b, e, 0.5f) + Random3(rng) * len * 0.1f, e },
                new List<float> { r, r * 0.85f, r * 0.7f }, 6, Color32.Lerp(c0, c1, 1f - depth / 4f), depth > 1);
            if (depth == 1) mb.Sphere(e, r * 0.9f, c1, 4, 6);
            int kids = 2;
            for (int i = 0; i < kids; i++)
            {
                Vector3 nd = dir + Random3(rng) * 0.9f;
                if (flat) nd.z *= 0.1f;
                nd.y = Mathf.Abs(nd.y) + 0.3f;
                Branch(mb, e, nd.normalized, len * 0.78f, r * 0.72f, depth - 1, rng, c0, c1, flat);
            }
        }

        static Vector3 Random3(System.Random rng) =>
            new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble() * 2 - 1);

        public static void Rock(MB mb, Vector3 c, Vector3 size, Color32 a, Color32 b, System.Random rng, float rough)
        {
            int s0 = mb.VertCount;
            mb.Sphere(c + Vector3.up * size.y * 0.5f, size * 0.5f, 8, 12, a);
            int seed = rng.Next(1000);
            for (int i = s0; i < mb.V.Count; i++)
            {
                Vector3 p = mb.V[i];
                Vector3 d = (p - c - Vector3.up * size.y * 0.5f);
                float n = Tex.ValueNoise(d.x * 30f + d.z * 13f, d.y * 30f, seed) - 0.5f;
                // facet: quantize radius
                Vector3 np = p + mb.N[i] * n * rough * size.magnitude * 0.5f;
                if (np.y < c.y) np.y = c.y;
                mb.V[i] = np;
                mb.C[i] = Color32.Lerp(a, b, Tex.ValueNoise(d.x * 50f, d.z * 50f + d.y * 20f, seed + 1));
            }
        }

        static void Roughen(MB mb, int s0, float amt, System.Random rng, Color32 a, Color32 b)
        {
            int seed = rng.Next(1000);
            for (int i = s0; i < mb.V.Count; i++)
            {
                Vector3 p = mb.V[i];
                float n = Tex.ValueNoise(p.x * 60f + p.z * 31f, p.y * 60f, seed) - 0.5f;
                mb.V[i] = p + mb.N[i] * n * amt * 2f;
                mb.C[i] = Color32.Lerp(a, b, Tex.ValueNoise(p.x * 90f, p.z * 90f + p.y * 40f, seed + 1));
            }
        }

        static void Fuzzy(MB mb, Vector3 c, float r, Color32 a, Color32 b, System.Random rng, float rough)
        {
            int s0 = mb.VertCount;
            mb.Sphere(c, r, a, 10, 14);
            for (int i = s0; i < mb.V.Count; i++)
            {
                float n = (float)rng.NextDouble();
                mb.V[i] = mb.V[i] + mb.N[i] * n * r * 0.12f * rough;
                mb.C[i] = Color32.Lerp(a, b, n);
            }
        }

        static void Cracks(MB mb, Vector3 at, System.Random rng)
        {
            Color32 k = C("120c08");
            for (int i = 0; i < 3; i++)
            {
                var p = new List<Vector3>();
                var r = new List<float>();
                Vector3 cur = at;
                for (int j = 0; j < 4; j++)
                {
                    p.Add(cur);
                    r.Add(0.0025f);
                    cur += new Vector3(((float)rng.NextDouble() - 0.5f) * 0.04f, ((float)rng.NextDouble() - 0.5f) * 0.04f, 0.0005f);
                }
                mb.Tube(p, r, 3, k, false);
            }
            mb.Sphere(at + new Vector3(0.02f, 0.02f, 0), 0.008f, C("1a1a1a"), 4, 5);
        }
    }
}

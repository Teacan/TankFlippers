
namespace TF
{
    public enum ItemCat : byte { Tool, Equipment, Decor, Plant, Supply, Tank, Part, Care, Room }
    public enum EquipType : byte { None, Filter, Heater, Light, AirPump, Skimmer }
    public enum ToolId : byte
    {
        Hands, Net, Sponge, GravelVac, Brush, Hose, Washer, Shrink, Pickaxe, Mop, Mister, Glove, Count
    }

    /// <summary>Prop models built procedurally by PropArt.</summary>
    public enum PM : ushort
    {
        None,
        // equipment
        FilterHOB, FilterCanister, FilterTurbo, HeaterBasic, HeaterSmart, HeaterTitan, LightBar, LightSpectrum, LightReef, AirPump,
        AirPumpSilent, Skimmer,
        // plants
        JavaFern, Anubias, AmazonSword, Vallisneria, MossBall, RedLudwigia, CarpetGrass, Kelp, SeaFan, BrainCoral, Staghorn, Anemone,
        MushroomCoral, CactusPlant,
        // rocks / wood
        LavaRock, RiverStone, SlateStack, LiveRock, ArchRock, Driftwood, Spiderwood,
        // ornaments
        Castle, ShipWreck, TreasureChest, Diver, Skull, RubberDuck, Toilet, PineappleHouse, Moai, Gnome, Columns, Lighthouse, Volcano,
        TinySofa, DoNotTapSign, GoldStatue, UFO, SunkenCar, Bathtub, GameConsole, Tombstone, CreepyDoll,
        // misc world props
        Package, Bucket, BrokenPart, SaltBag, FishBag, NewPart, PlasticPlant, Boot, SodaCan, Sock, TankBox,
        // gravel bags (substrate 0..5, same order as TankSpec.substrate)
        GravelRiver, GravelSand, GravelBlack, GravelNeon, GravelWhite, GravelSoil,
        // workshop: the cleaning table packed / unfolded, and glued-together decor (mesh built from its parts)
        TableCase, CleanTable, Creation,
        // minerals, crystals, shells, corals, rocks (appended: keep new values at the end)
        Geode, CrystalCluster, QuartzSpire, MineralRock, ClamShell, Conch, Scallops, Starfish, TableCoral, TubeCoral, PillarRocks,
        MossyBoulder, WhaleBones,
        // more of the same families (Pandazole models where the pack is imported, recoloured procedural ones otherwise)
        PlateCoral, FingerCoral, GemNode, CrystalShard, CopperNode, Sandstone, BeastSkull,
        // ocean decor (the "Ocean Assets - Starter Pack" models where it is imported, procedural ones otherwise)
        PirateShip, Submarine, SeaMine, SeaBase, OldChest, Rowboat, Buoy, ReefCoral, CoralSprig, SeaGrass,
        // outdoor pond gear (sits on the coping of a garden pond)
        PondFilter, PondFilterUV, PondAirPump, PondAirPumpPro,
        // shop furniture: shelves in their flat packs, the same shelves standing (same order, see Shelves)
        ShelfBoxSmall, ShelfBoxTall, ShelfBoxFish, ShelfSmall, ShelfTall, ShelfFish,
        // fish care, sold by the piece from a display tray (see CareArt)
        CareFlakes, CarePellets, CareWafers, CareGummies, CareConditioner, CareBites, CareSponges, CareBacteria,
        CareTest, CarePlant, CareShrimp, CareStones, CareTonic, CareSalt, CareVitamins,
        // more tank floors (substrate 6..23, same order as FloorArt.All): sacks, rolled mats, crates
        FloorCoral, FloorCobbles, FloorRedSand, FloorLava, FloorLitter, FloorMoss, FloorGrass, FloorClover, FloorShells, FloorSlate,
        FloorBark, FloorMarbles,
        FloorSeagrass, FloorTiles, FloorZen, FloorGlacier, FloorGold, FloorPlanks,
        // backdrops (TankSpec.background 0..24, same order as BackArt.All): a framed panel each
        BackClear, BackOcean, BackRocks, BackMidnight, BackJungle, BackSpace, BackSlate, BackBasalt, BackCanyon, BackLava, BackRoots,
        BackForest, BackBranches,
        BackBamboo, BackMoss, BackPlants, BackGrass, BackWaterfall, BackSandFall, BackReef, BackKelp, BackMangrove, BackTemple, BackWreck,
        BackIce,
        // terrariums (docs/TERRARIUMS.md): every model from here on is made in Blender and has the enum's name in Resources/Terra
        TCorkTunnel, TClimbBranch, TMopani, TBaskRocks, TSlateCave, TWaterBowl, THammock, TCoconutHide, TSandArch, TCowSkull, TJungleRuin,
        TBamboo, TLiana, TMushrooms, TTermiteMound, TLeafPile,
        TBeachChair, TCampfire, TTent, TPyramid, THotTub,
        TBromeliad, TPothos, TFern, TSnakePlant, TAloe, TBarrelCactus, TPricklyPear, TAirPlant, TMonstera, TOrchid, TMoss, TPitcher,
        TFlytrap, TJade, TSavannaGrass,
        THeatLamp, TCeramicHeater, TSolarFlood, TUVStrip, TUVTwin, TSunDeck, TDripper, TMistSystem, TRainMaker,
        TCarrier, TSprayBottle, TDroppings, TShedSkin,
        CritterBox, // (a carrier with bought animals in it)
        CareCrickets, CareWorms, CareSalad, CareMice, CareNectar, CareCalcium, CareRepti,
        // their floors (FloorArt 24..33), walls (BackArt 25..34) and posters (35..37), same order as there
        TFCoco, TFDesert, TFSphagnum, TFForest, TFCork, TFMud, TFBeech, TFCarpet, TFPaper, TFLeca,
        TWCork, TWTreeFern, TWBurrow, TWLedges, TWFig, TWJungle, TWCoco, TWLost, TWTermite, TWPueblo, TPDesert, TPRainforest, TPSavanna,
        TCritterMix,
        // aquascapes (docs/AQUASCAPES.md): models from Blender with real textures, the enum's name in Resources/Scape
        S_ZenStones, S_ZenUpright, S_ZenBranch, S_ZenStump, S_MossIsland, S_ArchLeft, S_ArchRight, S_ArchBridge, S_BonsaiL, S_BonsaiS,
        S_WaveCrest, S_WaveCurl, S_WaveFan, S_WaveBase, S_WaveCrestMoss, S_WaveCurlMoss, S_WaveFanMoss, S_WaveBaseMoss, S_CliffTall,
        S_CliffTwin,
        S_MossSlab, S_CornerRoot, S_Boulders, S_Stones, S_JungleRoot, S_PotShelf, S_MarshTangle, S_RootKnot, S_LeafBush, S_HillR,
        S_HillL, S_IsleL, S_IsleM, S_IsleS, S_SkyBonsai, S_SlateWallL, S_SlateWallR, S_SlateBridge, S_SlatePool, S_RootTrunk,
        S_RootWall, S_CorkShelves, S_CorkCliff, S_CorkRocks, S_PaleRoot, S_MossBranch, S_MossBow, S_FernBank, S_Stream, S_MossPanel,
        S_JavaFern, S_Bolbitis, S_Anubias, S_Buce, S_Vallis, S_Hygro, S_Lily, S_Feather, S_Rotala, S_Grass,
        S_GrassBush, S_Carpet, S_Frogbit, S_MRiccardia, S_MJava, S_MPellia, S_MSpiky, S_MWeeping, S_MRiccia, S_MFlame,
        S_MFissidens, S_MChristmas, S_MStar, S_MPeacock, S_MMiniChristmas,
        // their floors (FloorArt 34..38) and backdrops (BackArt 38..40)
        FAquaSand, FGardenSand, FAquaSoil, FBrook, FBlackEarth, WLightScreen, WTealFilm, WBlackFilm,
        // vivariums (docs/VIVARIUMS.md): pieces for the shore, made like the ones above; from S_Cattail on they are plants, from S_PondLily
        // on they float (and so does the raft)
        S_Waterfall, S_WaterfallTall, S_BrookStones, S_MangroveRoots, S_MangroveTree, S_BreathRoots, S_BaskLog, S_ShoreRoot, S_BromBranch,
        S_OrchidBranch,
        S_BaskStones, S_StepStones, S_PebbleShore, S_MudBank, S_LeafLitter, S_TurtleRaft,
        S_Cattail, S_Papyrus, S_Taro, S_Monstera, S_PeaceLily, S_JungleMix, S_Pothos, S_Bromeliad, S_PondLily, S_WaterLettuce, S_Duckweed,
        S_GiantPad,
        TPoolPump, TRiverPump,
        // drink pots, and the bucket's big brother
        TSipBowl, TFrogSip, TDripBottle, TCarryTank,
        // what the old floor of a tank is swept onto
        TDustpan,
        // the vet's case and what is in it (docs/VET.md)
        VetCase, VetDrops, VetJar, VetSyringe, VetSoak, VetSpray, VetGel,
        // room decoration for the shop (RoomItems): Blender models with the enum's name, then rugs and pictures from the sheet in
        // Resources/Art (PictureArt; the name without R_ / A_)
        QBubble, QSurf, QHelmet, QArcade, QGlobe, QAnchor, QPuffbag, QPalm, QMonstera, QCactus, QCoats, QGrandClock, QVase, QFeeder,
        QCutout, QNeptune, QFlamingo, QBass, QFishClock, QLifeRing, QOars, QPorthole, QNet, QFlags, QLights, QNeonFish, QNeonWave,
        QTrinkets, QBooks, QShells, QCork, QHooks, QPlates, QCuckoo, QSconce, QFern, QSwordfish, QShield, QMobile, QWhale, QShip,
        QLanterns, QMirrorBall,
        R_Persian, R_Koi, R_Wave, R_Stripe, R_Mat,
        A_Barnaby, A_Pearl, A_Mona, A_Admiral, A_Vincent, A_Kiss, A_Scream, A_Gothic, A_Adam, A_Watch, A_Keeper, A_Lady, A_Baroness,
        A_Rider, A_Lion, A_Frogking, A_Rex, A_Family, A_Anemones, A_Stilllife, A_Storm, A_Lilies, A_Starry, A_Wave, A_Pond, A_Mondrian,
        A_Goldies, A_Stitch, A_Popart, A_Banana, A_Harbour, A_Zoo, A_Bay, A_Splash, A_Surf, A_Jazz, A_Metal, A_Bmovie, A_Brush, A_Dive,
        A_Hang, A_Menu, A_Fishchart, A_Landchart, A_Anatomy, A_Blueprint, A_Eyechart, A_Evolution, A_Cycle, A_Enamel, A_Teamwork,
        A_Fins, A_Eotm, A_Lost, A_Farm, A_Carp, A_Map, A_Whale, A_Opening, A_Crayon,
        // Fishdex rewards (DexGoals, PropArtDex)
        DexGuppy, DexPearl, DexGlobe, DexHelix,
        // terrarium families (Nests, PropArtNest)
        EggNest, Incubator
    }

    /// <summary>What a piece from a care tray does when you use it on a tank of your own.</summary>
    public enum CareUse : byte { None, Feed, Heal, Clear, Test }

    public class ItemDef
    {
        public int id;
        public string name, desc;
        public ItemCat cat;
        public EquipType equip;
        public int tier;
        public int price;
        public int rep;         // reputation needed to buy
        public PM model;
        public float scale = 1f;
        public Water water;     // Fresh/Salt only items (None = any)
        public string theme;    // "pirate", "zen", "reef", "spooky", "goofy", "nature", "luxury", "scifi"
        public int beauty;      // decor score
        public ToolId tool;     // for tool upgrades
        public bool hidden;     // not in shop
        public int substrate = -1; // gravel bag: which substrate it pours (TankSpec.substrate)
        public int backdrop = -1;  // backdrop panel: which one it puts up (TankSpec.background)
        public bool pond;       // outdoor pond gear: fits garden ponds only (and ponds take nothing else)
        public int units;       // care tray: pieces in a full one (price = the whole tray)
        public float markup;    // care tray: what a customer pays for a piece, times what it cost you
        // care tray: a piece used on your own tank
        public CareUse use;
        public float strength;

        public bool land;       // made for terrariums (equipment: fits nothing else)
        public bool viv;        // made for a vivarium's shore and pool (land as well)
        public Diet diet;       // terrarium food: what kind of eater loves it

        public ItemDef W(Water w) { water = w; return this; }
        public ItemDef Ld() { land = true; return this; }

        public ItemDef Dt(Diet d)
        {
            diet = d;
            land = true;
            return this;
        }

        public ItemDef Th(string t) { theme = t; return this; }
        public ItemDef Hide() { hidden = true; return this; }
        public ItemDef Pd() { pond = true; return this; }
    }
}

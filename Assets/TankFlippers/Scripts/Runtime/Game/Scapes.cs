using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>One finished aquascape: the tank it was made for and where every piece stands. x = to the right, y = away from you (metres
    /// from the middle of the tank, seen from the front), yaw = degrees.</summary>
    public sealed class ScapeDef
    {
        public string name;
        public bool land;
        public Biome biome;
        public Vector3 size;
        public int floor, back, frame = 6, stand = 1, shape;
        /// <summary>A vivarium: the shape of its shore (VivShape), brackish water, and the seed its bank is drawn from (every piece was put
        /// where this bank is).</summary>
        public int viv, seed = 5;
        public bool brack;
        /// <summary>Something grows out of the top: no lamp hood over it.</summary>
        public bool open;
        public (PM m, float x, float y, float yaw)[] parts;
        /// <summary>The pieces that only make sense together: they snap to each other and count towards "complete".</summary>
        public PM[] set;
        /// <summary>Who lives in it (jobs, showrooms).</summary>
        public string[] fish;
        public string title, blurb;

        public TankSpec Spec(TankSpec like)
        {
            like.size = size;
            like.frame = frame;
            like.stand = stand;
            like.shape = shape;
            like.substrate = floor;
            like.background = back;
            like.water = land ? Water.Land : Water.Fresh;
            like.big = 0;
            like.viv = viv;
            like.brack = brack;
            if (viv > 0) like.seed = seed;
            return like;
        }

        public Vector3 At(int i) => new Vector3(-parts[i].x, 0, -parts[i].y);
        public Quaternion Rot(int i) => Quaternion.Euler(0, -parts[i].yaw, 0);

        public int IndexOf(PM m)
        {
            for (int i = 0; i < parts.Length; i++) if (parts[i].m == m) return i;
            return -1;
        }

        public int SetNo(PM m) => System.Array.IndexOf(set, m);
    }

    /// <summary>The aquascapes (docs/AQUASCAPES.md): sixteen finished pictures made from the pieces in ScapeItems, and nine vivariums
    /// (VivItems). They come as ready-made tanks in some cleaning jobs, and tell which pieces belong together when a player builds
    /// one.</summary>
    public static class Scapes
    {
        const float Zs = 0.45f;
        public static readonly ScapeDef[] All =
        {
            new ScapeDef { name = "Zen Garden", size = new Vector3(1.2f, 0.5f, Zs), floor = FloorArt.GardenSand, back = BackArt.LightScreen,
                parts = new[] { (PM.S_ZenBranch, 0.1f, 0.07f, 0f), (PM.S_ZenStones, -0.16f, -0.07f, 0f), (PM.S_ZenUpright, -0.41f, 0.03f, 0f), (PM.S_ZenStump, 0.463f, 0.04f, 0f),
                    (PM.S_MossIsland, 0.2f, -0.07f, 0f), (PM.S_MossIsland, -0.36f, -0.12f, 160f), (PM.S_Stones, 0.38f, -0.11f, 20f), (PM.S_Feather, 0f, 0.12f, 0f) },
                set = new[] { PM.S_ZenBranch, PM.S_ZenStones, PM.S_ZenUpright, PM.S_ZenStump }, fish = new[] { "Neon Tetra", "Dwarf Gourami" },
                title = "The Unraked Garden", blurb = "{0} used to rake the sand every morning. Then came a holiday, and the algae have no sense of balance. Please bring the peace back." },
            new ScapeDef { name = "Bonsai Arch", size = new Vector3(1.2f, 0.58f, Zs), floor = FloorArt.AquaSand, back = BackArt.LightScreen,
                parts = new[] { (PM.S_ArchBridge, 0f, 0.03f, 0f), (PM.S_ArchLeft, -0.32f, 0f, 0f), (PM.S_ArchRight, 0.32f, 0f, 0f), (PM.S_BonsaiL, 0.17f, 0.12f, 0f), (PM.S_BonsaiS, -0.2f, 0.11f, 0f),
                    (PM.S_Carpet, -0.45f, -0.12f, 0f), (PM.S_Carpet, 0.452f, -0.12f, 170f), (PM.S_Carpet, -0.47f, 0.09f, 90f), (PM.S_Carpet, 0.48f, 0.09f, 80f), (PM.S_Stones, 0.1f, -0.11f, 0f),
                    (PM.S_Grass, -0.14f, -0.085f, 0f) },
                set = new[] { PM.S_ArchBridge, PM.S_ArchLeft, PM.S_ArchRight, PM.S_BonsaiL, PM.S_BonsaiS }, fish = new[] { "Neon Tetra" },
                title = "Bonsai Under Water", blurb = "{0} grew these moss trees for three years, with nail scissors. Now you can't see them for algae. Careful with the sponge!" },
            new ScapeDef { name = "The Wave", size = new Vector3(1.2f, 0.5f, Zs), floor = FloorArt.AquaSoil, back = BackArt.TealFilm,
                parts = new[] { (PM.S_WaveCrestMoss, -0.395f, 0.02f, 0f), (PM.S_WaveCurlMoss, -0.12f, 0.02f, 0f), (PM.S_WaveFanMoss, 0.193f, 0.02f, 0f), (PM.S_WaveBaseMoss, -0.12f, -0.12f, 0f),
                    (PM.S_Carpet, 0.28f, -0.125f, 0f), (PM.S_Carpet, 0.46f, -0.085f, 60f), (PM.S_Grass, -0.46f, -0.09f, 0f) },
                set = new[] { PM.S_WaveCrestMoss, PM.S_WaveCurlMoss, PM.S_WaveFanMoss, PM.S_WaveBaseMoss }, fish = new[] { "Neon Tetra", "Zebra Danio" },
                title = "The Wave Has Algae", blurb = "Forty stones, two tubes of glue, one very big wave: {0}'s pride and joy won third prize. Under all that slime it still would." },
            new ScapeDef { name = "The Bare Wave", size = new Vector3(1.2f, 0.5f, Zs), floor = FloorArt.AquaSoil, back = BackArt.LightScreen,
                parts = new[] { (PM.S_WaveCrest, -0.395f, 0.02f, 0f), (PM.S_WaveCurl, -0.12f, 0.02f, 0f), (PM.S_WaveFan, 0.186f, 0.02f, 0f), (PM.S_WaveBase, -0.12f, -0.12f, 0f) },
                set = new[] { PM.S_WaveCrest, PM.S_WaveCurl, PM.S_WaveFan, PM.S_WaveBase }, fish = new[] { "Zebra Danio" },
                title = "Rock, Paper, Sponge", blurb = "{0} glued a wave out of grey stone and was going to plant it 'next week'. The algae were faster." },
            new ScapeDef { name = "Weeping Cliffs", size = new Vector3(0.62f, 0.55f, 0.46f), floor = FloorArt.AquaSand, back = 0, shape = 2, frame = 6,
                parts = new[] { (PM.S_CliffTall, -0.128f, 0.07f, 0f), (PM.S_CliffTwin, 0.126f, 0.09f, 0f), (PM.S_MossSlab, -0.17f, -0.12f, 10f), (PM.S_MossSlab, 0.17f, -0.11f, 165f),
                    (PM.S_Feather, 0.02f, 0.13f, 0f), (PM.S_Frogbit, 0.12f, 0.06f, 0f) },
                set = new[] { PM.S_CliffTall, PM.S_CliffTwin, PM.S_MossSlab }, fish = new[] { "Neon Tetra", "Guppy" },
                title = "Mountains in a Bowl", blurb = "{0} has two mountains and a beach on the sideboard. The weather in there has been terrible: please let the sun back in." },
            new ScapeDef { name = "Nature Corner", size = new Vector3(0.9f, 0.48f, 0.4f), floor = FloorArt.AquaSand, back = BackArt.LightScreen,
                parts = new[] { (PM.S_CornerRoot, -0.13f, 0.04f, 0f), (PM.S_Hygro, -0.367f, 0.133f, 0f), (PM.S_Hygro, -0.27f, 0.13f, 140f), (PM.S_Carpet, -0.3f, -0.105f, 0f),
                    (PM.S_Carpet, 0.322f, -0.04f, 30f), (PM.S_Grass, 0.25f, 0.08f, 0f), (PM.S_Grass, 0.17f, 0.1f, 90f), (PM.S_Rotala, 0.355f, 0.07f, 0f), (PM.S_JavaFern, -0.34f, 0.01f, 0f),
                    (PM.S_Bolbitis, -0.22f, -0.05f, 40f), (PM.S_Frogbit, -0.26f, 0.0f, 0f), (PM.S_Stones, 0.05f, -0.09f, 0f) },
                set = new[] { PM.S_CornerRoot, PM.S_Hygro, PM.S_Frogbit }, fish = new[] { "Neon Tetra", "Corydoras" },
                title = "A Corner of the River", blurb = "{0} built a piece of riverbank in the living room. The river's algae came along for free." },
            new ScapeDef { name = "Night Jungle", size = new Vector3(1.2f, 0.62f, Zs), floor = FloorArt.AquaSand, back = BackArt.TealFilm, frame = 0,
                parts = new[] { (PM.S_JungleRoot, 0f, 0.0f, 0f), (PM.S_Vallis, 0.35f, 0.07f, 0f), (PM.S_Vallis, 0.46f, 0.09f, 90f), (PM.S_Vallis, 0.49f, -0.02f, 200f), (PM.S_Hygro, -0.27f, 0.13f, 0f),
                    (PM.S_Hygro, -0.4f, 0.12f, 120f), (PM.S_Hygro, -0.5f, 0.07f, 220f), (PM.S_Hygro, 0.12f, 0.14f, 60f), (PM.S_Lily, 0.23f, 0.1f, 0f), (PM.S_Bolbitis, -0.43f, -0.02f, 0f),
                    (PM.S_Bolbitis, -0.2f, 0.02f, 150f), (PM.S_Grass, -0.33f, -0.11f, 0f), (PM.S_Grass, -0.48f, -0.11f, 60f), (PM.S_Stones, -0.14f, -0.15f, 0f), (PM.S_JavaFern, 0.2f, -0.1f, 0f),
                    (PM.S_Anubias, 0.34f, -0.09f, 60f), (PM.S_Stones, 0.42f, -0.125f, 90f) },
                set = new[] { PM.S_JungleRoot, PM.S_Vallis, PM.S_Hygro, PM.S_Lily }, fish = new[] { "Dwarf Gourami", "Neon Tetra", "Betta" },
                title = "Welcome to the Jungle", blurb = "Somewhere behind {0}'s glass is a jungle. The last person who cleaned it came out with a beard." },
            new ScapeDef { name = "Sunroom", size = new Vector3(0.9f, 0.42f, 0.4f), floor = FloorArt.AquaSoil, back = 0, stand = 3, open = true,
                parts = new[] { (PM.S_PotShelf, -0.2f, 0.11f, 0f), (PM.S_MarshTangle, 0.19f, 0.03f, 0f), (PM.S_Carpet, -0.28f, -0.08f, 0f), (PM.S_Carpet, 0.02f, -0.092f, 40f),
                    (PM.S_JavaFern, -0.12f, -0.02f, 0f), (PM.S_Hygro, -0.365f, 0.09f, 0f), (PM.S_Hygro, 0.0f, 0.13f, 100f), (PM.S_Anubias, -0.33f, -0.02f, 30f) },
                set = new[] { PM.S_PotShelf, PM.S_MarshTangle }, fish = new[] { "Guppy", "Neon Tetra" },
                title = "Herbs, Ferns and Fish", blurb = "{0} keeps the houseplants on top of the fish. Everybody was happy until the sun came round the corner and brought algae." },
            new ScapeDef { name = "Red Root Cube", size = new Vector3(0.6f, 0.55f, 0.4f), floor = FloorArt.AquaSand, back = BackArt.TealFilm, frame = 0,
                parts = new[] { (PM.S_RootKnot, 0.03f, 0.03f, 0f), (PM.S_LeafBush, -0.165f, 0.08f, 0f), (PM.S_Boulders, -0.12f, -0.1f, 0f), (PM.S_JavaFern, 0.02f, -0.06f, 0f),
                    (PM.S_Stones, 0.18f, -0.124f, 0f) },
                set = new[] { PM.S_RootKnot, PM.S_LeafBush, PM.S_Boulders }, fish = new[] { "Neon Tetra", "Betta" },
                title = "Red Hair, Don't Care", blurb = "{0}'s cube has a red-haired root in it that visitors talk to. Lately it can't see them any more." },
            new ScapeDef { name = "Root Hill", size = new Vector3(1.2f, 0.55f, Zs), floor = FloorArt.AquaSand, back = BackArt.LightScreen, stand = 2,
                parts = new[] { (PM.S_HillR, 0.28f, 0.03f, 0f), (PM.S_HillL, -0.06f, 0.03f, 0f), (PM.S_Vallis, 0.47f, 0.1f, 0f), (PM.S_Stones, -0.4f, -0.08f, 0f), (PM.S_Vallis, 0.38f, 0.12f, 40f) },
                set = new[] { PM.S_HillR, PM.S_HillL }, fish = new[] { "Neon Tetra", "Zebra Danio", "Corydoras" },
                title = "The Hill Is Alive", blurb = "{0} piled up a hill of roots and ferns on snow-white sand. The sand is green now. So is {0}." },
            new ScapeDef { name = "Floating Isles", size = new Vector3(1.2f, 0.56f, Zs), floor = FloorArt.AquaSoil, back = BackArt.TealFilm, open = true,
                parts = new[] { (PM.S_IsleL, 0.02f, 0.06f, 0f), (PM.S_IsleM, -0.27f, 0.03f, 0f), (PM.S_IsleM, 0.33f, 0.05f, 170f), (PM.S_IsleS, -0.14f, -0.12f, 0f), (PM.S_IsleS, 0.2f, -0.11f, 165f),
                    (PM.S_SkyBonsai, -0.5f, 0.14f, 0f), (PM.S_Carpet, -0.42f, -0.125f, 0f), (PM.S_Carpet, 0.45f, -0.075f, 90f) },
                set = new[] { PM.S_IsleL, PM.S_IsleM, PM.S_IsleS, PM.S_SkyBonsai }, fish = new[] { "Neon Tetra", "Guppy" },
                title = "Islands in the Slime", blurb = "{0}'s islands float. Nobody knows how. Nobody can see them either, so please start with the glass." },

            // ------------------------------------------------ terrariums
            new ScapeDef { name = "Moss Canyon", land = true, biome = Biome.Rainforest, size = new Vector3(0.72f, 0.88f, Zs), floor = FloorArt.BlackEarth, back = BackArt.BlackFilm, frame = 0,
                parts = new[] { (PM.S_SlateWallL, -0.221f, 0f, 0f), (PM.S_SlateWallR, 0.196f, 0f, 0f), (PM.S_SlateBridge, 0f, 0.1f, 0f), (PM.S_SlatePool, -0.01f, -0.085f, 0f) },
                set = new[] { PM.S_SlateWallL, PM.S_SlateWallR, PM.S_SlateBridge, PM.S_SlatePool }, title = "Fog Over the Canyon",
                blurb = "{0} built a gorge out of slate and moss, one stone at a time. Somebody in there has been finger-painting on the glass." },
            new ScapeDef { name = "Fallen Giant", land = true, biome = Biome.Rainforest, size = new Vector3(0.6f, 0.82f, Zs), floor = FloorArt.BlackEarth, back = BackArt.BlackFilm, frame = 0,
                parts = new[] { (PM.S_RootWall, 0.007f, 0.135f, 0f), (PM.S_RootTrunk, 0.02f, 0f, 0f), (PM.S_MJava, -0.08f, -0.14f, 0f), (PM.S_MStar, 0.2f, -0.13f, 60f),
                    (PM.S_JavaFern, 0.19f, 0.03f, 0f) },
                set = new[] { PM.S_RootWall, PM.S_RootTrunk }, title = "The Tree That Fell Indoors",
                blurb = "A storm took {0}'s favourite tree, so now it lives behind glass, with tenants. The tenants don't clean." },
            new ScapeDef { name = "Cork Ledges", land = true, biome = Biome.Woodland, size = new Vector3(0.9f, 0.72f, Zs), floor = FloorArt.BlackEarth, back = BackArt.BlackFilm, frame = 1,
                parts = new[] { (PM.S_CorkCliff, -0.12f, 0.098f, 0f), (PM.S_CorkShelves, 0.24f, 0.07f, 0f), (PM.S_CorkRocks, -0.06f, -0.14f, 0f), (PM.S_PaleRoot, -0.12f, -0.03f, 0f),
                    (PM.S_MStar, -0.36f, -0.11f, 0f), (PM.S_MFlame, 0.1f, -0.08f, 0f), (PM.S_MJava, 0.33f, -0.13f, 40f) },
                set = new[] { PM.S_CorkCliff, PM.S_CorkShelves, PM.S_CorkRocks, PM.S_PaleRoot }, title = "Nine Floors, No Lift",
                blurb = "{0} stacked cork until it looked like a mountain. The residents love it and leave footprints on every pane." },
            new ScapeDef { name = "Misty Corner", land = true, biome = Biome.Rainforest, size = new Vector3(0.6f, 0.74f, Zs), floor = FloorArt.BlackEarth, back = BackArt.BlackFilm, frame = 0,
                parts = new[] { (PM.S_MossBranch, 0.01f, 0.02f, 0f), (PM.S_FernBank, 0.01f, -0.05f, 0f), (PM.S_MossPanel, -0.068f, 0.14f, 0f), (PM.S_MossPanel, 0.062f, 0.14f, 180f) },
                set = new[] { PM.S_MossBranch, PM.S_FernBank, PM.S_MossPanel }, title = "Something Moved in the Mist",
                blurb = "{0} swears there is a frog in there. It might be the glass. It might be both. Find out with a sponge." },
            new ScapeDef { name = "Mossy Riverbank", land = true, biome = Biome.Rainforest, size = new Vector3(1.2f, 0.6f, Zs), floor = FloorArt.BlackEarth, back = BackArt.BlackFilm, frame = 1,
                parts = new[] { (PM.S_MossBow, -0.06f, 0.04f, 0f), (PM.S_FernBank, -0.345f, -0.05f, 0f), (PM.S_FernBank, 0.343f, 0.03f, 170f), (PM.S_Stream, 0.14f, -0.088f, 0f),
                    (PM.S_MossPanel, -0.367f, 0.14f, 0f), (PM.S_MossPanel, -0.09f, 0.14f, 0f), (PM.S_MossPanel, 0.17f, 0.14f, 0f), (PM.S_MossPanel, 0.36f, 0.14f, 0f) },
                set = new[] { PM.S_MossBow, PM.S_FernBank, PM.S_Stream, PM.S_MossPanel }, title = "The River Took a Day Off",
                blurb = "{0} keeps a mossy riverbank where the sofa used to be. It rains in there twice a day, and you can tell from the glass." },

            // ---------------- vivariums (docs/VIVARIUMS.md)
            // land and a pool, laid out in Blender on the very bank the game builds (Tools/blender/s_banks.py)
            new ScapeDef { name = "Crab Brook", land = true, viv = VivShape.Front, biome = Biome.Rainforest, size = new Vector3(0.9f, 0.62f, 0.47f), floor = FloorArt.BlackEarth,
                back = BackArt.TreeFern, frame = 0,
                parts = new[] { (PM.S_Waterfall, 0.21f, 0.05f, 0f), (PM.S_ShoreRoot, -0.2f, -0.015f, 0f), (PM.S_FernBank, -0.16f, 0.09f, 0f), (PM.S_PeaceLily, -0.32f, 0.09f, 30f),
                    (PM.S_LeafLitter, -0.05f, 0.02f, 20f), (PM.S_PebbleShore, 0f, -0.05f, 0f), (PM.S_WaterLettuce, -0.28f, -0.135f, 0f), (PM.S_Stones, 0.32f, -0.15f, 0f),
                    (PM.S_Anubias, 0.02f, -0.15f, 40f) },
                set = new[] { PM.S_Waterfall, PM.S_ShoreRoot, PM.S_FernBank }, fish = new[] { "Vampire Crab", "Vampire Crab", "Vampire Crab", "Cherry Shrimp", "Cherry Shrimp", "Cherry Shrimp",
                    "Cherry Shrimp", "Chili Rasbora", "Chili Rasbora", "Chili Rasbora", "Chili Rasbora", "Chili Rasbora" },
                title = "Pinch of Moss", blurb = "{0} keeps vampire crabs by a small waterfall. They bite nobody. The green pool, on the other hand, looks back at you." },
            new ScapeDef { name = "Mangrove Lagoon", land = true, viv = VivShape.Side, brack = true, biome = Biome.Rainforest, size = new Vector3(1.2f, 0.72f, 0.5f), floor = FloorArt.BlackEarth,
                back = BackArt.RainPic, frame = 1,
                parts = new[] { (PM.S_MangroveTree, 0.14f, 0.03f, 0f), (PM.S_MangroveRoots, -0.2f, 0.07f, 20f), (PM.S_MudBank, -0.36f, -0.115f, 0f), (PM.S_BreathRoots, -0.1f, -0.14f, 0f),
                    (PM.S_BreathRoots, 0.43f, 0.09f, 120f), (PM.S_Papyrus, -0.43f, 0.06f, 0f), (PM.S_LeafLitter, -0.13f, -0.03f, 60f), (PM.S_MangroveRoots, 0.42f, -0.05f, 200f) },
                set = new[] { PM.S_MangroveTree, PM.S_MangroveRoots, PM.S_MudBank }, fish = new[] { "Fiddler Crab", "Fiddler Crab", "Fiddler Crab", "Atlantic Mudskipper", "Silver Mono", "Silver Mono",
                    "Silver Mono" },
                title = "High Tide in the Hallway", blurb = "{0} has a piece of tropical coast at home: mud, mangroves and crabs that wave at the postman. Low tide smells of low tide." },
            new ScapeDef { name = "Amazon Bank", land = true, viv = VivShape.Front, biome = Biome.Rainforest, size = new Vector3(1.6f, 0.95f, 0.62f), floor = FloorArt.BlackEarth,
                back = BackArt.JungleWall, frame = 0,
                parts = new[] { (PM.S_WaterfallTall, 0.38f, 0.08f, 0f), (PM.S_MossBow, -0.32f, 0.06f, 0f), (PM.S_BromBranch, -0.32f, 0.12f, 0f), (PM.S_Monstera, -0.57f, 0.09f, 0f),
                    (PM.S_ShoreRoot, 0.02f, -0.01f, 0f), (PM.S_JungleMix, 0.02f, 0.15f, 0f), (PM.S_PondLily, -0.28f, -0.19f, 0f), (PM.S_GiantPad, 0.12f, -0.2f, 30f), (PM.S_Taro, 0.61f, 0.04f, 0f),
                    (PM.S_PebbleShore, -0.52f, -0.06f, 0f), (PM.S_Stones, 0.62f, -0.2f, 0f), (PM.S_JavaFern, -0.62f, -0.2f, 0f) },
                set = new[] { PM.S_WaterfallTall, PM.S_MossBow, PM.S_BromBranch }, fish = new[] { "Red-eyed Tree Frog", "Red-eyed Tree Frog", "Red-eyed Tree Frog", "Mourning Gecko", "Mourning Gecko",
                    "Splash Tetra", "Splash Tetra", "Splash Tetra", "Splash Tetra", "Marbled Hatchetfish", "Marbled Hatchetfish", "Marbled Hatchetfish", "Marbled Hatchetfish" },
                title = "Upstream Without a Sponge", blurb = "A metre and a half of river bank, with frogs on top and jumping fish below. {0} hasn't seen either of them since spring." },
            new ScapeDef { name = "Mountain Brook", land = true, viv = VivShape.Valley, biome = Biome.Woodland, size = new Vector3(0.9f, 0.52f, 0.47f), floor = FloorArt.Forest, back = BackArt.Cork,
                frame = 1,
                parts = new[] { (PM.S_BrookStones, 0.02f, 0.07f, 0f), (PM.S_BaskStones, -0.24f, -0.09f, 10f), (PM.S_FernBank, 0.2f, 0.07f, 0f), (PM.S_FernBank, -0.2f, 0.09f, 0f),
                    (PM.S_PebbleShore, 0.2f, 0.01f, 80f), (PM.S_MJava, 0.36f, -0.13f, 0f), (PM.S_MStar, 0.16f, 0f, 0f), (PM.S_LeafLitter, -0.26f, 0.02f, 0f) },
                set = new[] { PM.S_BrookStones, PM.S_BaskStones }, fish = new[] { "Fire-bellied Newt", "Fire-bellied Newt", "Fire-bellied Newt", "White Cloud Minnow", "White Cloud Minnow",
                    "White Cloud Minnow", "White Cloud Minnow", "White Cloud Minnow" },
                title = "Cold Feet", blurb = "{0}'s newts like it cool, clear and quiet. At the moment it is warm, green and embarrassing." },
            new ScapeDef { name = "Turtle Pond", land = true, viv = VivShape.Side, biome = Biome.Woodland, size = new Vector3(1.5f, 0.66f, 0.52f), floor = FloorArt.Forest, back = BackArt.Ledges,
                frame = 1,
                parts = new[] { (PM.S_BaskLog, 0.04f, -0.02f, 0f), (PM.S_BaskStones, -0.34f, -0.12f, 0f), (PM.S_Cattail, 0.6f, 0.13f, 0f), (PM.S_Cattail, 0.1f, 0.15f, 120f),
                    (PM.S_Papyrus, -0.58f, 0.04f, 0f), (PM.S_TurtleRaft, 0.42f, 0.03f, 20f), (PM.S_PondLily, 0.52f, -0.15f, 0f), (PM.S_Taro, -0.3f, 0.05f, 0f), (PM.S_PebbleShore, -0.12f, -0.03f, 75f),
                    (PM.S_Stones, 0.28f, -0.18f, 0f), (PM.S_Anubias, 0.36f, -0.12f, 0f) },
                set = new[] { PM.S_BaskLog, PM.S_BaskStones, PM.S_TurtleRaft }, fish = new[] { "Painted Turtle", "Map Turtle", "Zebra Danio", "Zebra Danio", "Zebra Danio", "Zebra Danio",
                    "Zebra Danio", "Zebra Danio" },
                title = "Two Turtles, One Log", blurb = "{0}'s turtles eat in the pool, sleep in the pool and do everything else in the pool. It is time for new water." },
            new ScapeDef { name = "Toad Marsh", land = true, viv = VivShape.Island, biome = Biome.Woodland, size = new Vector3(1.2f, 0.55f, 0.5f), floor = FloorArt.Sphagnum, back = BackArt.BlackFilm,
                frame = 1,
                parts = new[] { (PM.S_StepStones, 0.33f, 0f, 20f), (PM.S_Cattail, -0.45f, 0.12f, 0f), (PM.S_PeaceLily, 0.1f, 0.1f, 0f), (PM.S_BaskStones, -0.06f, 0f, 0f),
                    (PM.S_MJava, 0.14f, -0.05f, 0f), (PM.S_ShoreRoot, -0.27f, 0.02f, 0f), (PM.S_Duckweed, -0.38f, -0.14f, 0f), (PM.S_Cattail, 0.5f, 0.14f, 120f), (PM.S_PondLily, 0.25f, -0.16f, 0f),
                    (PM.S_Stones, 0f, -0.17f, 0f) },
                set = new[] { PM.S_StepStones, PM.S_Cattail, PM.S_BaskStones }, fish = new[] { "Fire-bellied Toad", "Fire-bellied Toad", "Fire-bellied Toad", "Fire-bellied Toad", "White Cloud Minnow",
                    "White Cloud Minnow", "White Cloud Minnow", "White Cloud Minnow", "White Cloud Minnow", "Cherry Shrimp", "Cherry Shrimp", "Cherry Shrimp" },
                title = "The Bark Is Worse", blurb = "The toads on {0}'s island bark like very small dogs, and when they are cross they show you their bellies. They are cross about the glass." },
            new ScapeDef { name = "Basilisk Falls", land = true, viv = VivShape.Side, biome = Biome.Rainforest, size = new Vector3(1.2f, 1f, 0.52f), floor = FloorArt.BlackEarth,
                back = BackArt.LostCity, frame = 0,
                parts = new[] { (PM.S_WaterfallTall, 0.04f, 0.02f, 0f), (PM.S_MossBranch, -0.34f, 0.06f, 0f), (PM.S_Monstera, -0.4f, 0.07f, 60f), (PM.S_JungleMix, -0.35f, -0.13f, 0f),
                    (PM.S_BaskLog, 0.29f, 0.06f, 0f), (PM.S_GiantPad, 0.36f, -0.16f, 0f), (PM.S_Pothos, 0.1f, 0.12f, 0f), (PM.S_Stones, 0.12f, -0.18f, 0f) },
                set = new[] { PM.S_WaterfallTall, PM.S_MossBranch, PM.S_GiantPad }, fish = new[] { "Green Basilisk", "Halfbeak", "Halfbeak", "Halfbeak", "Halfbeak", "Swordtail", "Swordtail",
                    "Swordtail" },
                title = "He Walked Across It Again", blurb = "{0} has a lizard that runs across the water. Lately it doesn't have to run: the water is thick enough to stroll on." },
            new ScapeDef { name = "Emerald Canopy", land = true, viv = VivShape.Front, biome = Biome.Rainforest, size = new Vector3(1.5f, 1.05f, 0.65f), floor = FloorArt.BlackEarth,
                back = BackArt.JungleWall, frame = 0,
                parts = new[] { (PM.S_RootTrunk, -0.36f, 0.09f, 0f), (PM.S_MossBranch, 0.32f, 0.04f, 0f), (PM.S_BromBranch, -0.02f, 0.1f, 0f), (PM.S_Monstera, -0.52f, 0.08f, 0f),
                    (PM.S_Taro, 0.58f, 0.06f, 0f), (PM.S_JungleMix, 0.02f, 0f, 0f), (PM.S_OrchidBranch, 0.18f, 0.13f, 0f), (PM.S_PondLily, 0.35f, -0.2f, 0f), (PM.S_GiantPad, -0.3f, -0.2f, 0f),
                    (PM.S_ShoreRoot, -0.5f, -0.02f, 0f), (PM.S_JavaFern, 0.02f, -0.22f, 0f) },
                set = new[] { PM.S_RootTrunk, PM.S_MossBranch, PM.S_BromBranch }, fish = new[] { "Emerald Tree Boa", "Neon Tetra", "Neon Tetra", "Neon Tetra", "Neon Tetra", "Neon Tetra", "Neon Tetra",
                    "Neon Tetra", "Neon Tetra", "Corydoras", "Corydoras", "Corydoras" },
                title = "Room With a Boa", blurb = "A snake the colour of money hangs over {0}'s pond and has not moved since Tuesday. Please clean around it." },
            new ScapeDef { name = "Poison Garden", land = true, viv = VivShape.Front, biome = Biome.Rainforest, size = new Vector3(0.62f, 0.6f, 0.42f), floor = FloorArt.Sphagnum, back = BackArt.Fig,
                frame = 0,
                parts = new[] { (PM.S_OrchidBranch, -0.05f, 0.04f, 0f), (PM.S_Bromeliad, 0.19f, 0.05f, 0f), (PM.S_JungleMix, -0.14f, 0.08f, 0f), (PM.S_MJava, -0.2f, -0.02f, 0f),
                    (PM.S_Duckweed, 0.13f, -0.13f, 0f), (PM.S_PebbleShore, 0.03f, -0.03f, 0f) },
                set = new[] { PM.S_OrchidBranch, PM.S_Bromeliad }, fish = new[] { "Blue Poison Dart Frog", "Blue Poison Dart Frog", "Blue Poison Dart Frog", "Mourning Gecko", "Mourning Gecko",
                    "Chili Rasbora", "Chili Rasbora", "Chili Rasbora", "Chili Rasbora" },
                title = "Do Not Lick", blurb = "{0} grows orchids, and between the orchids sit frogs that look like sweets. They are not sweets. There is a note on the lid." },
        };

        // ------------------------------------------------------------------ jobs
        /// <summary>Set in JobOffer.tasks when a finished scape waits in the client's (first) tank. Not a task: far beyond
        /// Task.Count.</summary>
        public const int JobBit = 1 << 30;
        /// <summary>The first tank of this job is a vivarium (one of ours, or an empty one that is to become it).</summary>
        public const int VivBit = 1 << 29;
        // width and depth of the first tank at the places that can have one (a scape brings its own tank)
        static readonly Dictionary<int, Vector2> room = new Dictionary<int, Vector2> { { 1, new Vector2(0.9f, 0.4f) }, { 2, new Vector2(0.6f, 0.35f) }, { 3, new Vector2(1.6f, 0.45f) },
            { 4, new Vector2(1.2f, 0.45f) }, { 6, new Vector2(2.4f, 0.7f) }, { 7, new Vector2(1.6f, 0.6f) }, { 8, new Vector2(2.2f, 0.8f) },
            { 17, new Vector2(2.0f, 0.75f) } };
        static bool Fits(ScapeDef s, Vector2 r) => s.size.x <= r.x + 0.03f && s.size.z <= r.y + 0.07f;

        static int Choose(JobOffer j)
        {
            if (!room.TryGetValue(j.loc, out var rm)) return -1;
            if (j.Viv)
            {
                var wet = new List<int>();
                for (int i = 0; i < All.Length; i++) if (All[i].viv > 0 && Fits(All[i], rm)) wet.Add(i);
                return wet.Count == 0 ? -1 : wet[new System.Random(j.seed * 37 + 11).Next(wet.Count)];
            }
            if (j.loc == 17) return -1; // (the zoo's aquariums and terrariums are far too big for a finished one)
            bool land = j.water == Water.Land;
            if (!land && j.water != Water.Fresh) return -1;
            var pool = new List<int>();
            var bio = land ? TerraJobs.BiomeOf(j) : Biome.Rainforest;
            for (int i = 0; i < All.Length; i++) if (All[i].land == land && All[i].viv == 0 && (!land || All[i].biome == bio) && Fits(All[i], rm)) pool.Add(i);
            return pool.Count == 0 ? -1 : pool[new System.Random(j.seed * 31 + 17).Next(pool.Count)];
        }

        /// <summary>The scape in this job's first tank (-1 = none).</summary>
        public static int For(JobOffer j) => j == null || (j.tasks & (JobBit | VivBit)) == 0 ? -1 : Choose(j);

        /// <summary>Turns a fresh cleaning offer into one with a scape in the tank (some of them).</summary>
        public static void Dress(JobOffer j, float chance = 0.5f)
        {
            if (j.Setup || j.Night || j.story || new System.Random(j.seed * 7 + 3).NextDouble() >= chance) return;
            int k = Choose(j);
            if (k < 0) return;
            var s = All[k];
            // a finished picture: nobody wants it rearranged or its floor dug out
            j.tasks &= ~(1 << (int)Task.Rearrange);
            if (j.Has(Task.GravelSwap)) j.tasks = j.tasks & ~(1 << (int)Task.GravelSwap) | 1 << (int)Task.Gravel;
            j.tasks |= 1 << (int)Task.Decor | JobBit;
            j.decorWanted = 0;
            j.pay = Mathf.RoundToInt(j.pay * 1.2f);
            j.title = s.title;
            j.blurb = string.Format(s.blurb, j.client) + (j.broken > 0
                ? s.land ? " The lamp gave up, too: a new one is by the van." : " Something on it is broken, too."
                : "") + (j.junk > 0 && !s.land ? " And somebody dropped things in it." : "");
        }

        /// <summary>Fine on its own anywhere: what a client who throws things into a tank may own. (The big pieces of a scape only come in
        /// the scape.)</summary>
        public static bool Loose(ItemDef d) =>
            !PropArt.IsNatural(d.model)
                || !d.land && !Rides.Afloats(d.model)
                    && (d.cat == ItemCat.Plant || d.model == PM.S_MossIsland || d.model == PM.S_MossSlab || d.model == PM.S_Boulders || d.model == PM.S_Stones || d.model == PM.S_LeafBush);

        // ------------------------------------------------------------------ building one
        /// <summary>Where the scape's tank goes: at the back edge of the slot's own tank, against the wall.</summary>
        public static Vector3 Back(ScapeDef s, Vector3 pos, float yaw, Vector3 slotSize) => pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, -(slotSize.z - s.size.z) * 0.5f);

        /// <summary>Tank-space spot of piece i, standing on the bed.</summary>
        public static Vector3 Spot(ScapeDef s, int i, TankView v)
        {
            var p = s.At(i);
            p.y = s.viv > 0 ? v.StandY(s.parts[i].m, 1f, p.x, p.z, -s.parts[i].yaw, v.BedY(p.x, p.z) - 0.006f) : s.parts[i].m == PM.S_Frogbit ? v.WaterTopLocal : v.BedY(p.x, p.z) - 0.006f;
            return p;
        }

        // ------------------------------------------------------------------ where dirt makes sense
        // where a player's eyes are who brushes it: in front of the tank, near and a step back (x, height above the gravel, distance from
        // the glass). Most stands are 75 cm high and the eyes 1.5 m above the ground.
        const float EyeY = 0.68f;
        static readonly Vector3[] eyes = { new Vector3(-0.55f, EyeY, 0.4f), new Vector3(0, EyeY, 0.4f), new Vector3(0.55f, EyeY, 0.4f),
            new Vector3(-0.5f, EyeY, 0.9f), new Vector3(0, EyeY, 0.9f), new Vector3(0.5f, EyeY, 0.9f) };
        static readonly Dictionary<int, List<Vector3>[]> seen = new Dictionary<int, List<Vector3>[]>();
        static readonly Dictionary<(int, int), byte[]> reach = new Dictionary<(int, int), byte[]>();

        /// <summary>The spots of every piece that can be seen (and brushed) while the whole picture stands in its tank, in the piece's own
        /// space. Every peer works this out for itself: only from the pieces and the layout, nothing of this particular tank.</summary>
        static List<Vector3>[] Seen(int k)
        {
            if (seen.TryGetValue(k, out var got)) return got;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var s = All[k];
            int n = s.parts.Length;
            const float px = 0.008f;
            var own = new List<Vector3>[n];
            var pts = new List<(Vector3 p, Vector3 o, int i)>(60000);
            var half = s.size * 0.5f;
            var hf = s.viv > 0 ? VivShape.Height(s.viv, s.size, s.seed) : null;
            for (int i = 0; i < n; i++)
            {
                own[i] = new List<Vector3>();
                var m = BlendArt.Hull(s.parts[i].m.ToString());
                if (m == null) continue;
                var v = m.vertices;
                var tr = m.triangles;
                var at = s.At(i);
                var rot = s.Rot(i);
                if (Rides.Afloats(s.parts[i].m)) at.y = s.size.y * (s.viv > 0 ? 0.2f : 0.8f);
                else if (hf != null) at.y = VivShape.Stand(hf, s.parts[i].m, 1f, at.x, at.z, -s.parts[i].yaw, hf(at.x, at.z));
                for (int t = 0; t + 2 < tr.Length; t += 3)
                {
                    Vector3 a = v[tr[t]], b = v[tr[t + 1]] - a, c = v[tr[t + 2]] - a;
                    int q = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(b.sqrMagnitude, Mathf.Max(c.sqrMagnitude, (b - c).sqrMagnitude))) / (px * 0.8f)), 1, 60);
                    for (int x = 0; x <= q; x++) for (int y = 0; y <= q - x; y++)
                    {
                        var o = a + b * ((float)x / q) + c * ((float)y / q);
                        var p = at + rot * o;
                        if (p.y > (hf != null ? hf(p.x, p.z) + 0.004f : 0.004f) && Mathf.Abs(p.x) < half.x + 0.01f && Mathf.Abs(p.z) < half.z + 0.01f) pts.Add((p, o, i));
                    }
                }
            }
            var ok = new bool[pts.Count];
            float ext = s.size.magnitude * 1.5f + 0.5f, top = s.size.y - 0.04f;
            int res = Mathf.CeilToInt(ext / px);
            var map = new float[res * res];
            var who = new int[res * res]; // whose point is the nearest one there
            var pix = new int[pts.Count];
            var dep = new float[pts.Count];
            foreach (var l in eyes)
            {
                var e = new Vector3(l.x, l.y, half.z + l.z);
                for (int i = 0; i < map.Length; i++) map[i] = float.MaxValue;
                for (int i = 0; i < pts.Count; i++)
                {
                    // on the picture plane in the middle of the tank; what one would only see through the lid (lamp, mesh) doesn't count
                    var d = pts[i].p - e;
                    pix[i] = -1;
                    if (d.z > -0.05f) continue;
                    float tz = (half.z - e.z) / d.z, ty = e.y > top && d.y < -0.001f ? (top - e.y) / d.y
                        : 0, tx = Mathf.Abs(e.x) > half.x && Mathf.Abs(d.x) > 0.001f ? (Mathf.Sign(e.x) * half.x - e.x) / d.x : 0;
                    if (!s.open && ty > tz && ty > tx) continue;
                    float u = -e.z / d.z, x = e.x + d.x * u, y = e.y + d.y * u - half.y;
                    int j = Mathf.Clamp((int)(y / px + res * 0.5f), 0, res - 1) * res + Mathf.Clamp((int)(x / px + res * 0.5f), 0, res - 1);
                    pix[i] = j;
                    dep[i] = d.magnitude;
                    if (dep[i] < map[j]) { map[j] = dep[i]; who[j] = pts[i].i; }
                }
                // (what only shows through a gap narrower than the brush doesn't count either)
                bool Free(int j, float d) => j < 0 || j >= map.Length || map[j] > d - 0.05f;
                // (leaves lying under the edge of somebody else's stone are hidden, even if it is only a finger's breadth above them)
                bool Under(int j, float d, int mine) => j >= 0 && j < map.Length && who[j] != mine && map[j] < d - 0.004f;
                for (int i = 0; i < pts.Count; i++)
                {
                    int j = pix[i], mine = pts[i].i;
                    float d = dep[i];
                    if (j < 0 || ok[i] || d > map[j] + 0.012f || Under(j, d, mine)) continue;
                    int round = (Under(j - 1, d, mine) ? 1 : 0) + (Under(j + 1, d, mine) ? 1 : 0) + (Under(j - res, d, mine) ? 1 : 0)
                        + (Under(j + res, d, mine) ? 1 : 0);
                    ok[i] = round < 3 && Free(j - 2, d) && Free(j + 2, d) && Free(j - 2 * res, d) && Free(j + 2 * res, d);
                }
            }
            for (int i = 0; i < pts.Count; i++) if (ok[i]) own[pts[i].i].Add(pts[i].o);
            Debug.Log("[TF] Scape \"" + s.name + "\": " + pts.Count + " spots looked at in " + sw.ElapsedMilliseconds + " ms");
            return seen[k] = own;
        }

        /// <summary>A dirty piece came into a client's finished scape: no dirt where its neighbours, the back wall or the floor are in the
        /// brush's way.</summary>
        public static void Reachable(PropRt p, TankView v)
        {
            var ds = p.v.dirt;
            if (ds == null || v == null || !PropArt.IsNatural(p.def.model)) return;
            var lp = v.WorldToLocal(p.T.position);
            for (int k = 0; k < All.Length; k++)
            {
                var s = All[k];
                if ((s.size - v.spec.size).sqrMagnitude > 0.0004f || s.floor != (v.spec.substrate & 63) || s.back != v.spec.background) continue;
                for (int i = 0; i < s.parts.Length; i++)
                {
                    if (s.parts[i].m != p.def.model) continue;
                    var at = s.At(i);
                    if (Mathf.Abs(at.x - lp.x) > 0.006f || Mathf.Abs(at.z - lp.z) > 0.006f) continue;
                    if (!reach.TryGetValue((k, i), out var cells)) reach[(k, i)] = cells = ds.Near(Seen(k)[i], 0.034f);
                    ds.Only(cells);
                    return;
                }
            }
        }

        // ------------------------------------------------------------------ pieces that belong together
        static readonly Dictionary<PM, int> setOf = new Dictionary<PM, int>();

        /// <summary>The scape whose signature piece this is (-1 = goes with anything).</summary>
        public static int SetOf(PM m)
        {
            if (setOf.Count == 0)
            {
                for (int i = 0; i < All.Length; i++) foreach (var x in All[i].set)
                    if (!setOf.ContainsKey(x)) setOf[x] = i;
            }
            return setOf.TryGetValue(m, out int k) ? k : -1;
        }

        /// <summary>"Part 2 of 4 of The Wave" or null.</summary>
        public static string PartText(PM m)
        {
            int k = SetOf(m);
            return k < 0 ? null : "Part " + (All[k].SetNo(m) + 1) + " of " + All[k].set.Length + " of the scape \"" + All[k].name + "\"";
        }

        /// <summary>Is there a partner in the tank that says where this piece belongs? `lp` = where it is aimed (tank space), `yaw` in tank
        /// space.</summary>
        public static bool Snap(World w, TankRt t, PropRt held, ref Vector3 lp, ref float yaw, float reach = 0.09f)
        {
            int k = SetOf(held.def.model);
            if (k < 0 || Rides.Afloats(held.def.model) || t == null || t.v == null) return false;
            var s = All[k];
            float best = reach;
            bool ok = false;
            var at = lp;
            float ya = yaw;
            foreach (var p in w.props.Values)
            {
                if (p.tank != t.id || p.slot >= 0 || p == held || p.holder != World.NoOne || p.def == null || s.SetNo(p.def.model) < 0) continue;
                var pl = t.v.WorldToLocal(p.T.position);
                float py = Mathf.DeltaAngle(t.v.transform.eulerAngles.y, p.T.eulerAngles.y);
                for (int a = 0; a < s.parts.Length; a++)
                    if (s.parts[a].m == p.def.model) for (int b = 0; b < s.parts.Length; b++)
                        if (b != a && s.parts[b].m == held.def.model)
                        {
                            var turn = Quaternion.Euler(0, py, 0) * Quaternion.Inverse(s.Rot(a));
                            var c = pl + turn * (s.At(b) - s.At(a));
                            c.y = lp.y;
                            float d = new Vector2(c.x - lp.x, c.z - lp.z).magnitude;
                            if (d >= best) continue;
                            // (turned away on purpose)
                            float want = (turn * s.Rot(b)).eulerAngles.y;
                            if (Mathf.Abs(Mathf.DeltaAngle(want, yaw)) > 50f) continue;
                            bool taken = false;
                            foreach (var q in w.props.Values) if (q != held && q.tank == t.id && q.def == held.def && q.holder == World.NoOne)
                            {
                                var ql = t.v.WorldToLocal(q.T.position);
                                if (new Vector2(ql.x - c.x, ql.z - c.z).magnitude < 0.03f) { taken = true; break; }
                            }
                            if (taken) continue;
                            best = d;
                            ok = true;
                            at = c;
                            ya = want;
                        }
            }
            if (ok) { lp = at; yaw = ya; }
            return ok;
        }

        /// <summary>Is there another piece of the same scape in this tank?</summary>
        public static bool Partner(World w, TankRt t, PropRt held)
        {
            int k = SetOf(held.def.model);
            if (k < 0 || t == null) return false;
            foreach (var p in w.props.Values) if (p != held && p.tank == t.id && p.def != null && p.def != held.def && All[k].SetNo(p.def.model) >= 0) return true;
            return false;
        }

        /// <summary>The scape whose signature pieces all stand where they belong (-1 = none). `with` = only if this piece is one of
        /// them.</summary>
        public static int Complete(World w, TankRt t, PropRt with = null)
        {
            if (t == null || t.v == null) return -1;
            List<PropRt> here = null;
            for (int k = 0; k < All.Length; k++)
            {
                var s = All[k];
                if (with != null && s.SetNo(with.def.model) < 0) continue;
                if (here == null)
                {
                    here = new List<PropRt>();
                    foreach (var p in w.props.Values) if (p.tank == t.id && p.slot < 0 && p.holder == World.NoOne && p.def != null && SetOf(p.def.model) >= 0) here.Add(p);
                }
                if (here.Count < s.set.Length) continue;
                int a = s.IndexOf(s.set[0]);
                foreach (var p in here)
                {
                    if (p.def.model != s.set[0]) continue;
                    var pl = t.v.WorldToLocal(p.T.position);
                    float py = Mathf.DeltaAngle(t.v.transform.eulerAngles.y, p.T.eulerAngles.y);
                    var turn = Quaternion.Euler(0, py, 0) * Quaternion.Inverse(s.Rot(a));
                    int n = 1;
                    for (int i = 1; i < s.set.Length; i++)
                    {
                        bool got = false;
                        for (int b = 0; b < s.parts.Length && !got; b++) if (s.parts[b].m == s.set[i])
                        {
                            var c = pl + turn * (s.At(b) - s.At(a));
                            foreach (var q in here) if (q.def.model == s.set[i])
                            {
                                var ql = t.v.WorldToLocal(q.T.position);
                                if (new Vector2(ql.x - c.x, ql.z - c.z).magnitude < 0.045f) { got = true; break; }
                            }
                        }
                        if (got) n++; else break;
                    }
                    if (n == s.set.Length) return k;
                }
            }
            return -1;
        }

        static readonly Dictionary<PM, Bounds> body = new Dictionary<PM, Bounds>();

        /// <summary>The stone and wood of a piece (soft leaves simply end at the glass: DirtSurface.Glass); a plant that is nothing but
        /// leaves counts as its inner part.</summary>
        static Bounds Body(PM m)
        {
            if (body.TryGetValue(m, out var b)) return b;
            var mesh = PropArt.Get(m);
            var v = mesh.vertices;
            var uv = mesh.uv;
            int n = 0;
            b = mesh.bounds;
            for (int i = 0; i < v.Length; i++) if (uv[i].x < 2047f)
            {
                if (n++ == 0) b = new Bounds(v[i], Vector3.zero); else b.Encapsulate(v[i]);
            }
            if (n < 60)
            {
                var e = mesh.bounds.extents;
                b = new Bounds(mesh.bounds.center, new Vector3(e.x * 1.2f, e.y * 2f, e.z * 1.2f));
            }
            return body[m] = b;
        }

        /// <summary>Keeps a piece inside the glass: its real footprint, not just its middle (a piece longer than the tank sits in the
        /// middle).</summary>
        public static void Keep(ItemDef d, TankView v, ref Vector3 lp, float yaw)
        {
            if (!PropArt.IsNatural(d.model)) return;
            var b = v.spec.shape == 0 && !Rides.Afloats(d.model) ? Body(d.model) : PropArt.Get(d.model).bounds;
            float s = d.scale, a = yaw * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            var half = v.spec.size * 0.5f;
            var c = new Vector2((b.center.x * ca + b.center.z * sa) * s, (-b.center.x * sa + b.center.z * ca) * s);
            float ex = (Mathf.Abs(b.extents.x * ca) + Mathf.Abs(b.extents.z * sa)) * s, ez = (Mathf.Abs(b.extents.x * sa) + Mathf.Abs(b.extents.z * ca)) * s;
            // (what grows out of the tank may lean over its rim)
            if (b.max.y * s > v.spec.size.y - 0.07f)
            {
                ex = Mathf.Min(ex, half.x * 0.4f);
                ez = Mathf.Min(ez, half.z * 0.5f);
            }
            float lx = half.x - ex - 0.004f, lz = half.z - ez - 0.004f;
            lp.x = (lx <= 0 ? 0 : Mathf.Clamp(lp.x + c.x, -lx, lx)) - c.x;
            lp.z = (lz <= 0 ? 0 : Mathf.Clamp(lp.z + c.y, -lz, lz)) - c.y;
        }
    }
}

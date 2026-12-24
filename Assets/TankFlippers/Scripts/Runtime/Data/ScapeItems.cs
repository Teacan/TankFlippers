namespace TF
{
    /// <summary>The pieces of the aquascapes as things to buy (models: Tools/blender/s_scapes.py, s_plants.py; the finished pictures:
    /// Game/Scapes.cs).</summary>
    public static class ScapeItems
    {
        public struct Row
        {
            public PM m;
            public string name, desc, theme;
            public int price, level, beauty;
            public bool plant, land;
            public Water water;
        }

        static Row S(PM m, string n, int p, int lv, int b, string d, string th = "nature") =>
            new Row { m = m, name = n, price = p, level = lv, beauty = b, desc = d, theme = th };

        static Row F(PM m, string n, int p, int lv, int b, string d, string th = "nature")
        {
            var r = S(m, n, p, lv, b, d, th);
            r.plant = true;
            r.water = Water.Fresh;
            return r;
        }

        static Row L(PM m, string n, int p, int lv, int b, string d, string th = "tropic")
        {
            var r = S(m, n, p, lv, b, d, th);
            r.land = true;
            return r;
        }

        /// <summary>In the order of the PM values. Saved by position: new ones go at the END (with their own loop in ItemDB).</summary>
        public static readonly Row[] All =
        {
            S(PM.S_ZenStones, "Garden Stones", 34, 0, 5, "Flat, grey and at peace with themselves.", "zen"),
            S(PM.S_ZenUpright, "Standing Stones", 38, 1, 5, "Three friends who stopped talking a thousand years ago.", "zen"),
            S(PM.S_ZenBranch, "Reaching Branch", 62, 1, 7, "Seventy centimetres of dark driftwood, pointing at something important.",
                "zen"),
            S(PM.S_ZenStump, "Bent Stump", 44, 1, 5, "It grew round a problem instead of through it.", "zen"),
            S(PM.S_MossIsland, "Moss Island", 24, 0, 4, "Four little hills of moss. Fits wherever something is missing.", "zen"),
            S(PM.S_ArchLeft, "Rooted Hill, Left", 78, 3, 7, "Stones held together by roots. Or the other way round."),
            S(PM.S_ArchRight, "Rooted Hill, Right", 78, 3, 7, "The other half of the hill. It leans the other way."),
            S(PM.S_ArchBridge, "Root Arch", 120, 3, 10, "Four old roots that shook hands. Fish swim through it all day, just because."),
            S(PM.S_BonsaiL, "Old Moss Bonsai", 110, 3, 9, "Driftwood with moss for leaves. No pruning shears, just nail scissors.", "zen"),
            S(PM.S_BonsaiS, "Young Moss Bonsai", 72, 2, 7, "Looks up to the big one.", "zen"),
            S(PM.S_WaveCrest, "Breaking Crest", 95, 4, 8, "Grey stone shards, glued into a wave that never lands.", "zen"),
            S(PM.S_WaveCurl, "The Curl", 105, 4, 9, "The eye of the wave. Exactly one fish wide.", "zen"),
            S(PM.S_WaveFan, "Wind Fan", 110, 4, 9, "Forty shards, all pointing where the storm went.", "zen"),
            S(PM.S_WaveBase, "Foam Line", 48, 4, 5, "Flat shards for the foot of the wave.", "zen"),
            S(PM.S_WaveCrestMoss, "Mossy Crest", 125, 5, 10, "The breaking crest, two patient years later."),
            S(PM.S_WaveCurlMoss, "Mossy Curl", 135, 5, 11, "The eye of the wave with green eyelashes."),
            S(PM.S_WaveFanMoss, "Mossy Fan", 140, 5, 11, "Forty shards and a lawn on every one of them."),
            S(PM.S_WaveBaseMoss, "Mossy Foam", 64, 5, 6, "Where the wave meets the meadow."),
            S(PM.S_CliffTall, "Weeping Cliff", 98, 2, 9, "A dark crag with moss running down it like rain."),
            S(PM.S_CliffTwin, "Twin Peaks", 76, 2, 7, "Two summits, one moss, no answers."),
            S(PM.S_MossSlab, "Mossy Slab", 32, 1, 4, "A flat rock with a very good carpet. Shrimp meet here."),
            S(PM.S_CornerRoot, "Corner Root", 104, 2, 10, "A forked root with ferns in every elbow. Belongs in a corner and knows it."),
            S(PM.S_Boulders, "Cracked Boulders", 42, 0, 5, "Round, green-grey and older than the tank, the house and the street."),
            S(PM.S_Stones, "Loose Stones", 14, 0, 2, "A handful of stones that look as if nobody put them there."),
            S(PM.S_JungleRoot, "Jungle Root", 92, 3, 9, "A mighty root with a grass wig. Do not mention the wig."),
            S(PM.S_PotShelf, "Windowsill Shelf", 68, 2, 7,
                "Three pots on a board above the water. The fish get the shade, you get the leaves.", "goofy"),
            S(PM.S_MarshTangle, "Marsh Tangle", 74, 2, 8, "A bit of swamp to go: roots, ferns and mystery."),
            S(PM.S_RootKnot, "Red Root Knot", 128, 4, 11, "A knot of roots with a red moss hairdo. The barber is a snail."),
            S(PM.S_LeafBush, "Leafy Bush", 46, 1, 6, "So green it hums."),
            S(PM.S_HillR, "Root Hill, Top", 132, 4, 11, "Boulders below, jungle above, branches sticking out like ideas."),
            S(PM.S_HillL, "Root Hill, Slope", 96, 4, 9, "Where the hill runs out and the sand begins."),
            S(PM.S_IsleL, "Floating Isle", 88, 5, 9, "A mossy rock that hovers. (Two thin rods. Tell nobody.)", "zen"),
            S(PM.S_IsleM, "Twin Isles", 74, 5, 8, "Two small islands with excellent neighbours.", "zen"),
            S(PM.S_IsleS, "Island Steps", 58, 5, 6, "Three stepping stones for someone very small and very brave.", "zen"),
            S(PM.S_SkyBonsai, "Sky Bonsai", 150, 6, 12, "Roots in the water, crown in your living room.", "zen"),

            L(PM.S_SlateWallL, "Canyon Side, Left", 92, 3, 9, "Wet slate and wild moss for the left pane."),
            L(PM.S_SlateWallR, "Canyon Side, Right", 92, 3, 9, "Wet slate and wild moss for the right pane."),
            L(PM.S_SlateBridge, "Slate Bridge", 84, 3, 8,
                "Stacked by hand, held by moss and optimism. Dark underneath: prime real estate."),
            L(PM.S_SlatePool, "Slate Pool", 46, 2, 6, "A black little pool between stones. Frogs charge admission."),
            L(PM.S_RootTrunk, "Fallen Trunk", 96, 3, 9, "Bleached driftwood that came down in a storm and stayed."),
            L(PM.S_RootWall, "Peat Bank", 82, 3, 8, "Earth, bark and moss, stacked against the back wall."),
            L(PM.S_CorkShelves, "Cork Terraces", 66, 1, 7, "Nine floors, no lift.", "savanna"),
            L(PM.S_CorkCliff, "Cork Cliff", 88, 1, 8, "Layer on layer of cork bark. Every crack is somebody's bedroom.", "savanna"),
            L(PM.S_CorkRocks, "Cork Boulders", 34, 0, 4, "Look heavy. Aren't. Great for impressing visitors.", "savanna"),
            L(PM.S_PaleRoot, "Pale Root", 40, 0, 5, "One crooked root, bleached by the sun. Lookout tower.", "savanna"),
            L(PM.S_MossBranch, "Mossy Climber", 78, 2, 8, "A branch in a green fur coat, from the floor to the lamp."),
            L(PM.S_MossBow, "Mossy Bow", 98, 3, 10, "An old root, bent over a stream that dried up. Moss took the lease."),
            L(PM.S_FernBank, "Fern Bank", 72, 2, 8, "A slope of ferns, ivy and moss. Something is always rustling."),
            L(PM.S_Stream, "Golden Brook", 58, 3, 7, "Gravel, stones and the feeling that there was water a second ago."),
            L(PM.S_MossPanel, "Living Wall", 76, 2, 8, "Moss, ferns and ivy on a panel. Put a few side by side and get lost."),

            F(PM.S_JavaFern, "Wild Java Fern", 22, 0, 4, "On a bit of wood, the way it likes to live."),
            F(PM.S_Bolbitis, "Water Fern", 28, 1, 5, "Dark, feathery, a little dramatic."),
            F(PM.S_Anubias, "Anubias on a Root", 24, 0, 4, "Grows one leaf a month and makes a speech about it."),
            F(PM.S_Buce, "Buce Stone", 30, 2, 5, "Tiny leaves in colours collectors whisper about."),
            F(PM.S_Vallis, "Tall Vallisneria", 20, 0, 4, "Ribbons right up to the surface. Never stops waving."),
            F(PM.S_Hygro, "Water Wisteria", 20, 0, 4, "Grows so fast you can hear it."),
            F(PM.S_Lily, "Lily Stems", 26, 1, 5, "Round leaves on long stalks. Umbrellas for fish."),
            F(PM.S_Feather, "Feather Stems", 18, 0, 4, "Soft green plumes for the back row."),
            F(PM.S_Rotala, "Red Rotala", 28, 2, 5, "Blushes under a good lamp."),
            F(PM.S_Grass, "Hairgrass Tuft", 12, 0, 2, "A tuft of grass. Mow with scissors, if you must."),
            F(PM.S_GrassBush, "Wild Grass Bush", 30, 2, 5, "Grass with big hair."),
            F(PM.S_Carpet, "Pearlweed Lawn", 18, 1, 3, "A square foot of the greenest green. Bubbles on sunny days."),
            F(PM.S_Frogbit, "Frogbit", 16, 0, 4, "Floats on top and lets its roots hang down. Goals."),

            F(PM.S_MRiccardia, "Riccardia Moss", 16, 1, 3, "Tiny coral-shaped cushions. For people who own tweezers."),
            F(PM.S_MJava, "Java Moss", 10, 0, 3, "The moss everybody starts with, and nobody ever gets rid of."),
            F(PM.S_MPellia, "Pellia", 15, 1, 3, "Flat little ribbons, deep green. Feels like velvet spaghetti."),
            F(PM.S_MSpiky, "Spiky Moss", 14, 1, 3, "Not actually spiky. It just likes the attitude."),
            F(PM.S_MWeeping, "Weeping Moss", 16, 1, 3, "Hangs its head. It's fine, it always looks like that."),
            F(PM.S_MRiccia, "Riccia", 14, 0, 3, "Bright green forks that fizz with bubbles."),
            F(PM.S_MFlame, "Flame Moss", 16, 2, 3, "Grows straight up in little green flames."),
            F(PM.S_MFissidens, "Fissidens", 22, 3, 4, "Each leaf is a feather. The aristocrat of mosses."),
            F(PM.S_MChristmas, "Christmas Moss", 14, 1, 3, "Hundreds of tiny fir trees. Festive all year."),
            F(PM.S_MStar, "Star Moss", 14, 0, 3, "Look from above: a whole galaxy."),
            F(PM.S_MPeacock, "Peacock Moss", 18, 2, 3, "Fans itself. Knows you're watching."),
            F(PM.S_MMiniChristmas, "Mini Christmas Moss", 16, 1, 3, "Like Christmas Moss, but for a smaller flat."),
        };
    }
}

namespace TF
{
    /// <summary>The pieces of the vivariums as things to buy (models: Tools/blender/s_vivarium.py; the finished ones:
    /// Game/Scapes.cs).</summary>
    public static class VivItems
    {
        static ScapeItems.Row D(PM m, string n, int p, int lv, int b, string d, string th = "tropic") =>
            new ScapeItems.Row { m = m, name = n, price = p, level = lv, beauty = b, desc = d, theme = th, land = true };

        static ScapeItems.Row P(PM m, string n, int p, int lv, int b, string d, string th = "tropic")
        {
            var r = D(m, n, p, lv, b, d, th);
            r.plant = true;
            return r;
        }

        /// <summary>In the order of the PM values. Saved by position: new ones go at the END (with their own loop in ItemDB).</summary>
        public static readonly ScapeItems.Row[] All =
        {
            D(PM.S_Waterfall, "Little Waterfall", 120, 1, 9,
                "Three steps of wet rock. Stand it on the shore, hang a pump on the back glass, and it runs."),
            D(PM.S_WaterfallTall, "Tall Waterfall", 210, 4, 13, "Half a metre of cliff. The water takes its time and so should you."),
            D(PM.S_BrookStones, "Brook Steps", 74, 2, 7,
                "Stones that a small stream would choose for itself. Needs a pump to be a small stream."),
            D(PM.S_MangroveRoots, "Mangrove Roots", 66, 1, 7,
                "Arches of roots, feet in the mud. Fish live between them, crabs on top, rent is shared."),
            D(PM.S_MangroveTree, "Mangrove Tree", 145, 3, 10, "A tree that decided the sea was a fine place to stand."),
            D(PM.S_BreathRoots, "Breathing Roots", 24, 1, 4, "Mangroves breathe through these. Mudskippers sit on them and stare."),
            D(PM.S_BaskLog, "Basking Log", 48, 0, 6, "From the water up into the sun. Every turtle in the county wants the top end."),
            D(PM.S_ShoreRoot, "Shore Root", 58, 1, 7,
                "Washed up in a storm, stayed for the view. The way out of the water for short legs."),
            D(PM.S_BromBranch, "Bromeliad Branch", 88, 2, 9, "A branch with four bromeliads and a small swimming pool in each."),
            D(PM.S_OrchidBranch, "Orchid Branch", 96, 3, 10, "Orchids on driftwood. Whispering near it is appreciated."),
            D(PM.S_BaskStones, "Basking Stones", 42, 0, 5, "Flat river stones in a heap. Warm on top, wet at the bottom."),
            D(PM.S_StepStones, "Stepping Stones", 38, 0, 5, "Across the pool without wet feet. The basilisk doesn't see the point."),
            D(PM.S_PebbleShore, "Pebble Beach", 16, 0, 3, "A handful of beach. Collected by a crab, sorted by size."),
            D(PM.S_MudBank, "Mud Bank", 22, 1, 4, "Prime real estate, if you are a fiddler crab. Comes with holes."),
            D(PM.S_LeafLitter, "Leaf Litter", 9, 0, 2, "Autumn in a bag. Something small is already living in it."),
            D(PM.S_TurtleRaft, "Turtle Raft", 34, 0, 5, "Floats, carries one turtle, or five if they stack. They will stack."),
            P(PM.S_Cattail, "Cattails", 26, 0, 5, "Three brown sausages on sticks. The pond's most famous vegetable."),
            P(PM.S_Papyrus, "Papyrus", 32, 1, 6, "The first notebook in history, unprinted."),
            P(PM.S_Taro, "Elephant Ears", 36, 1, 6, "Leaves so big that a frog can rent one out."),
            P(PM.S_Monstera, "Wild Monstera", 40, 2, 7, "The same plant as in your living room, only this one is winning."),
            P(PM.S_PeaceLily, "Peace Lily", 28, 0, 5, "White flags all year round. Nobody has ever fought next to it."),
            P(PM.S_JungleMix, "Jungle Corner", 64, 3, 9, "Six plants that grew together and now refuse to be separated."),
            P(PM.S_Pothos, "Trailing Pothos", 22, 0, 4, "Hangs its roots into the pool and drinks what the fish leave behind."),
            P(PM.S_Bromeliad, "Red Bromeliad", 30, 1, 6, "A rosette with a cup of rain in it. Tadpoles welcome."),
            P(PM.S_PondLily, "Water Lilies", 30, 1, 7, "Four pads and a flower. Floats by itself, opens by itself, shows off by itself."),
            P(PM.S_WaterLettuce, "Water Lettuce", 18, 0, 4, "Floats, looks like salad, is not salad. The turtle disagrees."),
            P(PM.S_Duckweed, "Duckweed", 8, 0, 3, "One is a plant, a thousand are a carpet. By Friday you have the carpet."),
            P(PM.S_GiantPad, "Giant Lily Pad", 58, 3, 8, "Carries a small frog, a big frog, or a very careful crab.")
        };
    }
}

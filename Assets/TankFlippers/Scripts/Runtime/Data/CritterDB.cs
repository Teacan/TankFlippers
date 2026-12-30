using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>How an animal is built and moves (CritterView draws it, CritterSim decides where it goes).</summary>
    public enum CritKind : byte
    {
        Lizard, Chameleon, Snake, Frog, Tortoise, Spider, Scorpion, Mantis, Snail, Rex, Crab, Skipper, Turtle, Nessie
    }
    public enum Biome : byte { Desert, Woodland, Rainforest }
    public enum Diet : byte { Insects, Worms, Salad, Mice, Nectar }

    /// <summary>What makes a land animal: its Blender model and coat, how it moves, and the climate it wants. Temperatures in °C (cool side
    /// to warm side; `bask` = the hot spot under the lamp, 0 = needs none), humidity in percent. Sources: docs/TERRARIUMS.md.</summary>
    public class Critter
    {
        public string model, skin;
        public CritKind kind;
        public Biome biome;
        public Diet diet;
        public bool climbs, night;
        public float tMin, tMax, bask, hMin, hMax;
        /// <summary>What water is to it: 0 something to stay out of, 1 it walks in and along the bottom, 2 it swims, 3 it runs across the
        /// top.</summary>
        public byte water;
        /// <summary>Can't do without a pool: Fresh or Brackish (None = land is enough).</summary>
        public Water pool = Water.None;
        // table manners and moods, for the community rules (Community): the longest land animal and the longest fish it takes for dinner,
        // metres
        public float bite, fishBite;
        public bool toxic, amph, loner;
        float aspect; /// <summary>Its height, in body lengths.</summary>

        public float Tall
        {
            get
            {
                if (aspect <= 0)
                {
                    var b = BlendArt.Mesh(model).bounds.size;
                    aspect = Mathf.Clamp(b.y / Mathf.Max(0.01f, b.z), 0.08f, 0.6f);
                }
                return aspect;
            }
        }

        public string PoolName => pool == Water.Brackish ? "brackish pool" : pool == Water.Fresh ? "freshwater pool" : "";
        public float Temp => (tMin + tMax) * 0.5f;
        public float Hum => (hMin + hMax) * 0.5f;
        public string TexName => string.IsNullOrEmpty(skin) ? model : model + "_" + skin;
        public string Climate => Mathf.RoundToInt(tMin) + "–" + Mathf.RoundToInt(tMax) + " °C, " + Mathf.RoundToInt(hMin) + "–" + Mathf.RoundToInt(hMax) + "% humidity";
        public string DietName => diet == Diet.Insects ? "Insects" : diet == Diet.Worms ? "Worms" : diet == Diet.Salad ? "Salad" : diet == Diet.Mice ? "Mouse cookies" : "Fruit nectar";
        public string BiomeName => biome == Biome.Desert ? "Desert" : biome == Biome.Woodland ? "Woodland" : "Rainforest";
    }

    /// <summary>The land animals, at the END of FishDB (saves store species by position: new ones go to the end of this list). Every colour
    /// morph is a species of its own, rarer than the wild one.</summary>
    public static class CritterDB
    {
        const Rarity C = Rarity.Common, U = Rarity.Uncommon, R = Rarity.Rare, E = Rarity.Epic, L = Rarity.Legendary;
        const FishCat Nm = FishCat.Normal, Go = FishCat.Goofy, Ab = FishCat.Absurd;
        const Biome De = Biome.Desert, Wo = Biome.Woodland, Ra = Biome.Rainforest;
        static Critter last;
        static FishSpecies lastSp;

        /// <summary>A new kind of animal. len = metres from nose to tail (a touch bigger than life: you want to see it).</summary>
        static FishSpecies A(string name, string latin, Rarity r, FishCat cat, string model, CritKind kind, Biome biome, Diet diet, float len, float speed, Behave b, float t0, float t1, float bask,
            float h0, float h1, bool climbs, bool night, string desc)
        {
            var s = FishDB.N(name, latin, Water.Land, r, cat, desc);
            s.length = len;
            s.behave = b;
            s.speed = speed;
            s.tempC = (t0 + t1) * 0.5f;
            s.critter = last = new Critter { model = model, skin = "", kind = kind, biome = biome, diet = diet, climbs = climbs, night = night, tMin = t0, tMax = t1, bask = bask, hMin = h0,
                hMax = h1 };
            Community.Manners(last);
            lastSp = s;
            return s;
        }

        /// <summary>A colour morph of the animal before it.</summary>
        static FishSpecies M(string skin, string name, Rarity r, string desc)
        {
            var p = lastSp;
            var s = FishDB.N(name, p.latin, Water.Land, r, p.cat, desc);
            s.length = p.length;
            s.behave = p.behave;
            s.speed = p.speed;
            s.tempC = p.tempC;
            var c = p.critter;
            s.critter = new Critter { model = c.model, skin = skin, kind = c.kind, biome = c.biome, diet = c.diet, climbs = c.climbs, night = c.night, tMin = c.tMin, tMax = c.tMax, bask = c.bask,
                hMin = c.hMin, hMax = c.hMax, water = c.water, pool = c.pool };
            Community.Manners(s.critter);
            return s;
        }

        internal static void AddAll()
        {
            const CritKind Li = CritKind.Lizard, Sn = CritKind.Snake, Fr = CritKind.Frog, To = CritKind.Tortoise, Ch = CritKind.Chameleon;
            const Behave No = Behave.Normal, Sk = Behave.Skittish, La = Behave.Lazy, Bi = Behave.Biter;
            const Diet In = Diet.Insects, Wm = Diet.Worms, Sa = Diet.Salad, Mi = Diet.Mice, Ne = Diet.Nectar;

            // ---------------------------------------------------------------- desert and steppe
            A("Leopard Gecko", "Eublepharis macularius", C, Nm, "LeopardGecko", Li, De, In, 0.24f, 0.9f, No, 24, 32, 32, 30, 40, false, true,
                "Stores fat in its tail and has eyelids, which most geckos can only dream of. Smiles at nothing.");
            M("albino", "Albino Leopard Gecko", U, "Same gecko, less ink. Squints at bright lamps and at your prices.");
            M("blizzard", "Blizzard Leopard Gecko", R, "Not a single spot. A leopard that forgot to be a leopard.");
            A("Bearded Dragon", "Pogona vitticeps", C, Nm, "BeardedDragon", Li, De, In, 0.36f, 0.8f, La, 21, 29, 39, 30, 50, false, false,
                "Waves with one arm to say 'you're the boss'. Does it to everyone, including the lamp.");
            M("citrus", "Citrus Bearded Dragon", U, "Bright as a lemonade stand. Contains no lemon. We checked.");
            M("zero", "Zero Bearded Dragon", R, "No pattern, no colour, no comment. Silver from nose to tail.");
            A("Armadillo Lizard", "Ouroborus cataphractus", R, Nm, "ArmadilloLizard", Li, De, In, 0.19f, 0.8f, Sk, 22, 30, 36, 25, 40, false, false,
                "Bites its own tail and becomes a spiky doughnut. Legally still a lizard.");
            A("Hognose Snake", "Heterodon nasicus", U, Nm, "HognoseSnake", Sn, De, Mi, 0.52f, 0.8f, No, 24, 32, 32, 40, 50, false, false,
                "Upturned nose, tiny ego. When threatened it plays dead, badly, with its tongue out.");
            M("lavender", "Lavender Hognose", R, "Faints in pastel. An opera singer in snake form.");
            A("Hermann's Tortoise", "Testudo hermanni", C, Nm, "HermannsTortoise", To, De, Sa, 0.2f, 0.6f, La, 24, 29, 36, 25, 60, false, false,
                "Will outlive you, your lease and this company. Runs surprisingly fast towards strawberries.");
            M("ivory", "Ivory Hermann's Tortoise", E, "Pale as fresh plaster. The other tortoises pretend not to stare.");
            A("Pancake Tortoise", "Malacochersus tornieri", R, Go, "PancakeTortoise", To, De, Sa, 0.18f, 0.9f, No, 24, 30, 35, 30, 50, false, false,
                "Flat, soft and served with butter. The syrup is a natural secretion, please don't ask.");
            A("Desert Hairy Scorpion", "Hadrurus arizonensis", U, Nm, "EmperorScorpion", CritKind.Scorpion, De, In, 0.17f, 0.9f, Bi, 24, 32, 0, 20, 40, false, true,
                "Hairy, sandy and permanently offended.");
            last.skin = "desert";

            // ---------------------------------------------------------------- woodland and savanna
            A("Blue-tongued Skink", "Tiliqua scincoides", U, Nm, "BlueTongueSkink", Li, Wo, Sa, 0.36f, 0.6f, La, 24, 29, 35, 35, 50, false, false,
                "A sausage with legs. Shows its blue tongue to scare you. Works on nobody.");
            A("Frilled Dragon", "Chlamydosaurus kingii", R, Nm, "FrilledDragon", Li, Wo, In, 0.42f, 1.2f, Sk, 25, 30, 38, 50, 70, true, false, "Opens an umbrella when it's upset. It is upset a lot.");
            A("Ball Python", "Python regius", C, Nm, "BallPython", Sn, Wo, Mi, 0.74f, 0.5f, La, 25, 32, 32, 50, 60, false, true, "Rolls up into a ball whenever life gets complicated. Relatable.");
            M("banana", "Banana Ball Python", U, "Yellow with brown spots. Do not peel.");
            M("pied", "Piebald Ball Python", R, "Half painted. The artist was paid by the hour.");
            A("Corn Snake", "Pantherophis guttatus", C, Nm, "CornSnake", Sn, Wo, Mi, 0.82f, 0.9f, No, 24, 31, 30, 40, 50, false, true,
                "The golden retriever of snakes. Escapes through gaps that don't exist.");
            M("snow", "Snow Corn Snake", U, "White, pink and full of mouse cookies.");
            M("ghost", "Ghost Corn Snake", R, "Boo. Hisses it under its breath.");
            A("Red-footed Tortoise", "Chelonoidis carbonarius", U, Nm, "RedFootedTortoise", To, Wo, Sa, 0.27f, 0.6f, La, 22, 33, 34, 50, 80, false, false,
                "Wears red socks to every occasion. Never takes them off, not even in the bath.");
            A("Fire Salamander", "Salamandra salamandra", U, Nm, "FireSalamander", Li, Wo, Wm, 0.2f, 0.5f, La, 12, 20, 0, 70, 95, false, true,
                "Looks like a warning sign, feels like a wet glove. Only comes out when the weather is awful.");
            M("orange", "Orange Fire Salamander", R, "Traffic-cone edition. Has never been in a fire and would like to keep it that way.");
            M("leucistic", "Leucistic Salamander", E, "Moonlight on four very slow legs.");
            A("Redknee Tarantula", "Brachypelma hamorii", U, Nm, "RedkneeTarantula", CritKind.Spider, Wo, In, 0.16f, 0.8f, No, 21, 27, 0, 50, 70, false, true,
                "Eight knees, all of them fabulous. More afraid of you than you are of... no, it's even.");
            M("cobalt", "Cobalt Blue Tarantula", R, "Electric blue and always in a mood. Admire from a distance.");
            M("greenbottle", "Greenbottle Blue Tarantula", R, "Orange bottom, blue legs, green back. Got dressed in the dark, nailed it.");

            // ---------------------------------------------------------------- rainforest
            A("Crested Gecko", "Correlophus ciliatus", C, Nm, "CrestedGecko", Li, Ra, Ne, 0.21f, 1.2f, Sk, 20, 24, 0, 50, 80, true, true,
                "Eyelashes to die for, no eyelids to go with them. Licks its own eyeballs clean.");
            M("harlequin", "Harlequin Crested Gecko", U, "Patterned like a court jester. Jumps before it thinks.");
            M("lilly", "Lilly White Crested Gecko", E, "Cream on top, gecko underneath. Costs more than your van.");
            A("Giant Day Gecko", "Phelsuma grandis", U, Nm, "DayGecko", Li, Ra, Ne, 0.21f, 1.4f, Sk, 22, 33, 34, 60, 80, true, false, "Highlighter green. Walks on glass as if it paid rent there.");
            M("azure", "Azure Day Gecko", R, "Somebody turned the hue slider. We are not complaining.");
            A("Green Iguana", "Iguana iguana", U, Nm, "GreenIguana", Li, Ra, Sa, 0.56f, 0.8f, No, 26, 33, 38, 60, 80, true, false,
                "Starts as a cute green stick, ends as a two-metre flatmate who eats all the salad.");
            M("axanthic", "Blue Axanthic Iguana", E, "The blue one. Knows it's the blue one.");
            A("Tokay Gecko", "Gekko gecko", U, Nm, "TokayGecko", Li, Ra, In, 0.27f, 1.3f, Bi, 25, 29, 0, 60, 80, true, true,
                "Yells its own name at three in the morning. Bites first, asks for insects later.");
            M("powder", "Powder Blue Tokay", R, "Same temper, softer colours. Don't fall for it.");
            A("Leaf-tailed Gecko", "Uroplatus phantasticus", R, Nm, "LeafTailedGecko", Li, Ra, In, 0.2f, 1f, Sk, 20, 25, 0, 75, 95, true, true,
                "Pretends to be a dead leaf. If your terrarium looks empty, count the leaves.");
            M("autumn", "Autumn Leaf-tailed Gecko", E, "Goes with every season as long as it's October.");
            A("Veiled Chameleon", "Chamaeleo calyptratus", U, Nm, "VeiledChameleon", Ch, Ra, In, 0.3f, 0.4f, La, 21, 32, 33, 50, 80, true, false,
                "Walks like it's buffering. One eye on you, one eye on the cricket.");
            M("turquoise", "Turquoise Veiled Chameleon", R, "In a good mood, apparently for ever.");
            A("Panther Chameleon", "Furcifer pardalis", R, Nm, "PantherChameleon", Ch, Ra, In, 0.29f, 0.4f, La, 22, 31, 32, 60, 90, true, false,
                "Every colour the printer had left. Its tongue is longer than its patience.");
            M("sunset", "Sunset Panther Chameleon", E, "Looks like a postcard, stares like a landlord.");
            A("Disco Chameleon", "Chamaeleo saturdaynightus", E, Go, "DiscoChameleon", Ch, Ra, In, 0.29f, 0.7f, No, 22, 31, 32, 60, 90, true, false,
                "Camouflage only works on a dance floor. Hates slow songs.");
            A("Blue Poison Dart Frog", "Dendrobates tinctorius", R, Nm, "DartFrog", Fr, Ra, In, 0.075f, 1.1f, No, 21, 26, 0, 80, 100, false, false,
                "Small, blue and full of confidence. Harmless in captivity, but don't tell it that.");
            M("golden", "Golden Dart Frog", R, "Nature's 'do not touch' sign in 24 carat.");
            M("strawberry", "Strawberry Dart Frog", E, "Red body, blue jeans. Carries its tadpoles piggyback to a private pool.");
            A("Red-eyed Tree Frog", "Agalychnis callidryas", U, Nm, "RedEyedTreeFrog", Fr, Ra, In, 0.09f, 1.1f, Sk, 23, 29, 0, 60, 90, true, true,
                "Sleeps on a leaf all day, opens its eyes, scares everybody, goes back to sleep.");
            M("moonlight", "Moonlight Tree Frog", R, "Glows a little. Refuses to explain.");
            A("White's Tree Frog", "Ranoidea caerulea", C, Nm, "WhitesTreeFrog", Fr, Ra, In, 0.11f, 0.7f, La, 23, 29, 0, 50, 70, true, true,
                "Dumpy, waxy, delighted. Sits on your lid and judges your cleaning.");
            M("snowflake", "Snowflake Tree Frog", R, "Freckled with snow in the middle of the tropics.");
            A("Pacman Frog", "Ceratophrys ornata", C, Nm, "PacmanFrog", Fr, Ra, Wm, 0.13f, 0.5f, La, 24, 29, 0, 60, 80, false, true,
                "A mouth with a frog attached. Has never met a finger it didn't want to try.");
            M("strawberry", "Strawberry Pacman Frog", U, "Looks like dessert, thinks the same about you.");
            M("samurai", "Samurai Blue Pacman Frog", R, "Honour, discipline, worms.");
            A("Frog Prince", "Rana nobilissima", E, Go, "FrogPrince", Fr, Ra, In, 0.13f, 0.8f, No, 22, 28, 0, 60, 90, false, false,
                "Still waiting for the kiss. Accepts crickets and a small castle in the meantime.");
            A("Green Tree Python", "Morelia viridis", R, Nm, "GreenTreePython", Sn, Ra, Mi, 0.76f, 0.5f, La, 24, 31, 31, 50, 75, true, true,
                "Drapes itself over a branch like expensive washing and stays there until Thursday.");
            M("canary", "Canary Tree Python", R, "Born yellow, turns green when it grows up. This one refuses to grow up.");
            M("blue", "Blue Tree Python", E, "Collectors whisper when it moves. It hasn't moved yet.");
            A("Orchid Mantis", "Hymenopus coronatus", R, Nm, "OrchidMantis", CritKind.Mantis, Ra, In, 0.1f, 0.6f, No, 24, 30, 0, 60, 80, true, false,
                "A flower that prays. Mostly for you to come closer.");
            M("leafgreen", "Giant Leaf Mantis", U, "Wears leaf green, folds its hands, plots.");
            A("Emperor Scorpion", "Pandinus imperator", U, Nm, "EmperorScorpion", CritKind.Scorpion, Ra, In, 0.19f, 0.7f, No, 24, 30, 0, 70, 85, false, true,
                "Huge claws, gentle soul. Rules a kingdom of one flowerpot.");
            M("uv", "Blacklight Scorpion", E, "All scorpions glow under ultraviolet light. This one brings its own.");
            A("Giant African Snail", "Lissachatina fulica", C, Nm, "GiantSnail", CritKind.Snail, Ra, Sa, 0.15f, 0.5f, La, 22, 28, 0, 70, 90, true, true,
                "The size of your fist and twice as hungry. The only snail you're paid to keep in.");
            M("jade", "Jade Giant Snail", R, "Shell like a museum piece, table manners like a lawnmower.");

            // ---------------------------------------------------------------- not in any book
            A("Business Gecko", "Gekko corporatus", E, Go, "BusinessGecko", Li, Wo, In, 0.24f, 1.2f, No, 20, 26, 0, 40, 60, true, false,
                "Has a suitcase, a tie and a nine o'clock. Wants to talk to you about your extended warranty.");
            A("Baguette Python", "Python boulangerensis", E, Ab, "BaguettePython", Sn, Wo, Mi, 0.7f, 0.6f, La, 24, 32, 34, 20, 45, false, false,
                "Crunchy outside, soft inside. Goes stale when it's humid. The ducks at the lake have been asking about it.");
            A("Tiny T. Rex", "Tyrannosaurus minimus", L, Ab, "TinyTRex", CritKind.Rex, Ra, Mi, 0.26f, 1.5f, Behave.Aggressive, 24, 32, 34, 50, 80, false, false,
                "Sixty-six million years late and furious about it. Cannot clap. Please don't laugh.");
            M("magma", "Magma T. Rex", L, "The same dinosaur, now with lava. Do not keep on a paper floor.");
            lastSp = null;
            last = null;
            Shore();
            Pool();
            Goofy();
        }

        /// <summary>Who lives where land and water meet (vivariums, docs/VIVARIUMS.md). `w` = what water is to it, `pool` = the pool it
        /// needs.</summary>
        static void Shore()
        {
            const CritKind Li = CritKind.Lizard, Fr = CritKind.Frog, Cr = CritKind.Crab, Tu = CritKind.Turtle;
            const Behave No = Behave.Normal, Sk = Behave.Skittish, La = Behave.Lazy;
            const Diet In = Diet.Insects, Wm = Diet.Worms, Sa = Diet.Salad, Mi = Diet.Mice, Ne = Diet.Nectar;
            const Water Fw = Water.Fresh, Bw = Water.Brackish;
            void W(byte water, Water pool) { last.water = water; last.pool = pool; }

            A("Vampire Crab", "Geosesarma dennerle", U, Nm, "VampireCrab", Cr, Ra, Wm, 0.085f, 1.1f, Sk, 21, 28, 0, 75, 95, false, true,
                "Purple claws, yellow eyes, no interest in blood. Tomato juice at most.");
            W(1, Fw);
            M("devil", "Red Devil Vampire Crab", R, "Red all over and smaller than its reputation.");
            M("mandarin", "Mandarin Vampire Crab", R, "Vitamin C with claws.");
            A("Fiddler Crab", "Minuca pugnax", C, Nm, "FiddlerCrab", Cr, Ra, Wm, 0.095f, 1.1f, No, 24, 29, 0, 70, 90, false, false,
                "One claw for eating, one for waving. Has been waving at the postman since March.");
            W(1, Bw);
            M("coral", "Coral Fiddler Crab", U, "The big claw is orange. It would like you to notice.");
            A("Fire-bellied Newt", "Cynops orientalis", C, Nm, "FireBellyNewt", Li, Wo, Wm, 0.13f, 0.6f, La, 14, 20, 0, 65, 90, false, false,
                "Black on top, traffic light underneath. Hangs in the water like a thought.");
            W(2, Fw);
            M("golden", "Golden Newt", R, "Somebody left the gold filter on. It suits it.");
            A("Fire-bellied Toad", "Bombina orientalis", C, Nm, "FireBelliedToad", Fr, Wo, In, 0.08f, 0.9f, No, 18, 24, 0, 60, 85, false, false,
                "Green and warty until it is annoyed. Then it shows you its belly, and you read the warning.");
            W(2, Fw);
            M("yellow", "Yellow-bellied Toad", U, "The European edition. Same warning, different colour.");
            M("azure", "Azure Fire-bellied Toad", E, "Blue on top, orange below. A very small sunset.");
            A("Atlantic Mudskipper", "Periophthalmus barbarus", U, Nm, "Mudskipper", CritKind.Skipper, Ra, Wm, 0.15f, 0.9f, Sk, 25, 30, 0, 75, 95, false, false,
                "A fish that read about legs and decided to improvise. Rents a hole in the mud.");
            W(2, Bw);
            M("gold", "Gold-dust Mudskipper", R, "Rolled in glitter, then in mud. In that order.");
            A("Chinese Water Dragon", "Physignathus cocincinus", U, Nm, "WaterDragon", Li, Ra, In, 0.58f, 1f, Sk, 25, 31, 34, 65, 85, true, false,
                "Sits on a branch over the water. When startled it falls in, on purpose.");
            W(2, Fw);
            M("cobalt", "Cobalt Water Dragon", E, "Somebody ordered the dragon in blue.");
            A("Green Basilisk", "Basiliscus plumifrons", R, Nm, "GreenBasilisk", Li, Ra, In, 0.46f, 1.4f, Sk, 25, 31, 33, 65, 85, true, false,
                "Runs across water. Has never explained how, only that you should clear the way.");
            W(3, Fw);
            M("teal", "Teal Basilisk", E, "Matches the water it doesn't touch.");
            A("Dwarf Caiman", "Paleosuchus palpebrosus", E, Nm, "DwarfCaiman", Li, Ra, Mi, 0.5f, 0.7f, Behave.Biter, 25, 32, 34, 65, 90, false, true,
                "The smallest one there is. Still a caiman. Count your fingers, then count them again.");
            W(2, Fw);
            M("sunny", "Sunny Caiman", L, "Yellow like a rubber duck. Do not squeeze.");
            A("Mourning Gecko", "Lepidodactylus lugubris", C, Nm, "MourningGecko", Li, Ra, Ne, 0.1f, 1.4f, Sk, 22, 28, 0, 60, 85, true, true,
                "All of them are ladies. They need no gentlemen, just jam. Gets on with frogs.");
            M("dusk", "Dusky Mourning Gecko", U, "The same lady in her evening dress.");
            A("Emerald Tree Boa", "Corallus caninus", R, Nm, "EmeraldTreeBoa", CritKind.Snake, Ra, Mi, 0.82f, 0.5f, La, 25, 30, 30, 70, 90, true, true,
                "Folded over a branch like a towel at a very expensive spa. Loves a view of the water.");
            M("lagoon", "Lagoon Tree Boa", E, "Turquoise. It knows the holiday brochure is about it.");
            A("Painted Turtle", "Chrysemys picta", C, Nm, "PaintedTurtle", Tu, Wo, Sa, 0.19f, 0.8f, La, 20, 27, 32, 50, 80, false, false,
                "Red trim, yellow stripes, opinions. Sunbathes in a stack if there are enough of them.");
            W(2, Fw);
            M("pastel", "Pastel Painted Turtle", R, "Looks as if it went through the wash twice.");
            A("Map Turtle", "Graptemys geographica", U, Nm, "MapTurtle", Tu, Wo, Wm, 0.18f, 0.8f, Sk, 20, 27, 32, 50, 80, false, false, "Has a map on its shell and still can't find the food bowl.");
            W(2, Fw);
            A("Musk Turtle", "Sternotherus odoratus", U, Nm, "MuskTurtle", Tu, Wo, Wm, 0.13f, 0.7f, La, 20, 27, 31, 50, 80, false, true,
                "Nickname: Stinkpot. Would rather walk along the bottom than swim. Never pick it up.");
            W(2, Fw);
            A("Loch Mess", "Nessiteras untidius", L, Ab, "LochMess", CritKind.Nessie, Wo, Sa, 0.36f, 0.8f, No, 10, 24, 0, 55, 95, false, false,
                "Every blurry photo of it was taken in this shop. Wears a tartan hat, eats salad, tidies nothing up.");
            W(2, Fw);
            M("pink", "Pink Loch Mess", L, "Even less believable. Has a fan club in Inverness.");
            A("Count Crabula", "Geosesarma draculae", E, Go, "CountCrabula", Cr, Ra, Ne, 0.1f, 1f, No, 21, 28, 0, 75, 95, false, true,
                "Cape, collar, impeccable manners. Can't enter a terrarium unless he is invited.");
            W(1, Fw);
            lastSp = null;
            last = null;
        }

        /// <summary>Small fish for the pool: Blender models too. They are ordinary fish and just as happy in an aquarium.</summary>
        static void Pool()
        {
            const Water Fw = Water.Fresh, Bw = Water.Brackish;
            const Body Fi = Body.Fish;
            FishSpecies P(string name, string latin, Water w, Rarity r, string model, string skin, float len, float h, float wd, Behave b, float speed, int price, float temp, string a, string c,
                string d, string desc)
            {
                var s = FishDB.N(name, latin, w, r, Nm, desc).Shape(Fi, len, h, wd).Col(a, c, d).B(b, speed).Pr(price);
                s.blend = model;
                s.skin = skin;
                s.tempC = temp;
                return s;
            }
            P("Chili Rasbora", "Boraras brigittae", Fw, C, "ChiliRasbora", "", 0.045f, 0.3f, 0.16f, Behave.Schooling, 1.1f, 7, 25f, "#C8281E", "#F05A32", "#1E1A1E",
                "Two centimetres of pure drama. Hot, but only to look at.");
            P("Splash Tetra", "Copella arnoldi", Fw, U, "SplashTetra", "", 0.07f, 0.24f, 0.16f, Behave.Surface, 1.4f, 28, 26f, "#B8A88A", "#E05A3C", "#2A2A2A",
                "Lays its eggs on a leaf above the water, then splashes them for two days so they stay wet. Dad does the splashing.");
            P("Marbled Hatchetfish", "Carnegiella strigata", Fw, U, "MarbledHatchetfish", "", 0.06f, 0.42f, 0.14f, Behave.Surface, 1.2f, 32, 26f, "#CFC6A8", "#4A3A2A", "#E8E0C8",
                "Looks like half a plate and jumps like a cricket. Keep the lid shut.");
            P("Halfbeak", "Dermogenys pusilla", Fw, U, "Halfbeak", "", 0.085f, 0.18f, 0.14f, Behave.Surface, 1.3f, 26, 26f, "#C8CDBE", "#D8A03C", "#8A9088",
                "The lower jaw arrived, the upper one is still in the post.");
            P("Silver Mono", "Monodactylus argenteus", Bw, U, "SilverMono", "", 0.1f, 0.7f, 0.16f, Behave.Schooling, 1.3f, 48, 27f, "#D8DEE4", "#F0C83C", "#1E1E22",
                "A silver coin with fins. Shoals in the mangroves and never pays for anything.");
            P("Cherry Shrimp", "Neocaridina davidi", Fw, C, "CherryShrimp", "", 0.045f, 0.25f, 0.2f, Behave.Bottom, 0.45f, 6, 23f, "#D8281E", "#F05040", "#FFD0C0",
                "Cleans all day with ten tiny hands. You could learn something.");
            P("Blue Velvet Shrimp", "Neocaridina davidi 'Blue'", Fw, U, "CherryShrimp", "blue", 0.045f, 0.25f, 0.2f, Behave.Bottom, 0.45f, 18, 23f, "#1E4AC8", "#3C78E8", "#BFD4FF",
                "The same cleaner in evening wear.");
        }

        /// <summary>Two more oddballs for every kind of home (Tools/blender/g_goofy.py). New ones go after these: saves count them.</summary>
        static void Goofy()
        {
            const CritKind Li = CritKind.Lizard, Fr = CritKind.Frog, To = CritKind.Tortoise;
            const Behave No = Behave.Normal, La = Behave.Lazy;
            const Diet In = Diet.Insects, Sa = Diet.Salad, Mi = Diet.Mice;
            void Swims() { last.water = 2; last.pool = Water.Fresh; }
            FishSpecies P(string name, string latin, Rarity r, string model, float len, float h, float wd, Behave b, float speed, string a, string c, string d, string desc)
            {
                var s = FishDB.N(name, latin, Water.Fresh, r, Go, desc).Shape(Body.Fish, len, h, wd).Col(a, c, d).B(b, speed);
                s.blend = model;
                s.tempC = 24f;
                return s;
            }

            // aquarium
            P("Snorkel Bass", "Micropterus touristicus", R, "SnorkelBass", 0.17f, 0.62f, 0.42f, La, 0.8f, "#4FB89A", "#FFD21E", "#FF7A1E",
                "Can't swim, doesn't trust gills. Wears a mask, a snorkel and a rubber duck. Please don't tell the others.");
            P("Taxi Boxfish", "Ostracion taximeter", E, "TaxiBoxfish", 0.16f, 0.5f, 0.32f, No, 1.3f, "#FFC61A", "#1B1B20", "#FFFFFF",
                "Takes the long way round the castle. The meter is running, and so are the wheels.");
            // terrarium
            A("Caravan Tortoise", "Testudo campingplatzii", E, Go, "CaravanTortoise", To, De, Sa, 0.3f, 0.5f, La, 23, 30, 34, 30, 55, false, false,
                "Took 'mobile home' at its word. Sleeps two, has an awning and satellite TV, top speed: Thursday.");
            A("Viking Dragon", "Pogona ragnarokii", E, Go, "VikingDragon", Li, De, In, 0.36f, 0.9f, No, 21, 29, 38, 30, 50, false, false,
                "Discovered the food bowl five hundred years before anybody else. The beard is braided every Saturday.");
            // vivarium
            A("Lifeguard Frog", "Rana salvavidas", R, Go, "LifeguardFrog", Fr, Ra, In, 0.13f, 0.9f, No, 22, 29, 0, 60, 90, false, false,
                "No running at the pool. No diving. No eating the shrimp. Has never got its own hair wet.");
            Swims();
            A("Handbag Caiman", "Paleosuchus coco", E, Go, "HandbagCaiman", Li, Ra, Mi, 0.5f, 0.7f, La, 25, 32, 34, 65, 90, false, false,
                "The hat is straw, the pearls are real, and the handbag is genuine tourist. Do not ask which one.");
            Swims();
            lastSp = null;
            last = null;
        }

        /// <summary>The four mixed children (<see cref="Nests.Mixed"/>), behind the fish hybrids. Coats: Tools/art/hybrid_skins.py.</summary>
        internal static void AddMixed()
        {
            void Kid(string skin)
            {
                last.skin = skin;
                lastSp.bred = true;
            }
            A("Leopard Dragon", "Pogona macularia", R, Go, "BeardedDragon", CritKind.Lizard, De, Diet.Insects, 0.34f, 0.9f, Behave.Lazy, 23, 31, 38, 30, 45, false, false,
                "Spots from mum, beard from dad, and the walk of somebody who wears designer from nose to tail.").Pr(420);
            Kid("leopard");
            A("Popcorn Snake", "Pantherophis cinematicus", R, Go, "CornSnake", CritKind.Snake, Wo, Diet.Mice, 0.75f, 0.7f, Behave.Lazy, 24, 30, 32, 45, 60, true, false,
                "Buttery on top, striped like the bag underneath. Goes quiet at once when the lights go down.").Pr(520);
            Kid("popcorn");
            A("Bubblegum Frog", "Agalychnis masticans", E, Go, "RedEyedTreeFrog", CritKind.Frog, Ra, Diet.Insects, 0.09f, 1.2f, Behave.Normal, 22, 28, 0, 65, 90, true, false,
                "Sticks to glass, leaves and the underside of tables. Blows a bubble when it is content.").Pr(760);
            Kid("bubblegum");
            A("Undecided Chameleon", "Chamaeleo fortasse", E, Ab, "VeiledChameleon", CritKind.Chameleon, Ra, Diet.Insects, 0.3f, 0.5f, Behave.Lazy, 23, 30, 32, 50, 85, true, false,
                "Could not agree on a colour, so it wears all of them. Ask again in five minutes.").Pr(980);
            Kid("undecided");
        }

        /// <summary>The climate an enclosure should have for the animals in it: where their ranges meet (or the middle, if they never
        /// do).</summary>
        public static bool Want(IEnumerable<FishSpecies> who, out float t, out float h, out float t0, out float t1, out float h0, out float h1)
        {
            t0 = h0 = -999;
            t1 = h1 = 999;
            int n = 0;
            float ts = 0, hs = 0;
            foreach (var s in who)
            {
                var c = s.critter;
                if (c == null) continue;
                n++;
                t0 = Mathf.Max(t0, c.tMin);
                t1 = Mathf.Min(t1, c.tMax);
                h0 = Mathf.Max(h0, c.hMin);
                h1 = Mathf.Min(h1, c.hMax);
                ts += c.Temp;
                hs += c.Hum;
            }
            t = 26;
            h = 55;
            if (n == 0)
            {
                t0 = 22;
                t1 = 30;
                h0 = 40;
                h1 = 70;
                return false;
            }
            if (t0 > t1) t0 = t1 = ts / n;
            if (h0 > h1) h0 = h1 = hs / n;
            t = (t0 + t1) * 0.5f;
            h = (h0 + h1) * 0.5f;
            return true;
        }
    }
}

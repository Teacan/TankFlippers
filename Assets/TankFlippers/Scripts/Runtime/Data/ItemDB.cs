using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public static partial class ItemDB
    {
        public static readonly List<ItemDef> All = new List<ItemDef>();
        static readonly Dictionary<int, ItemDef> byId = new Dictionary<int, ItemDef>();
        static readonly Dictionary<PM, ItemDef> byModel = new Dictionary<PM, ItemDef>();

        public static ItemDef Get(int id) => byId.TryGetValue(id, out var d) ? d : null;
        public static ItemDef ByModel(PM m) => byModel.TryGetValue(m, out var d) ? d : null;

        static ItemDef Add(string name, ItemCat cat, PM model, int price, int rep, int beauty, string desc)
        {
            var d = new ItemDef { id = All.Count, name = name, cat = cat, model = model, price = price, rep = rep, beauty = beauty, desc = desc };
            All.Add(d);
            byId[d.id] = d;
            if (model != PM.None && !byModel.ContainsKey(model)) byModel[model] = d;
            return d;
        }

        static ItemDef Eq(string name, EquipType t, int tier, PM model, int price, int rep, string desc)
        {
            var d = Add(name, ItemCat.Equipment, model, price, rep, 0, desc);
            d.equip = t;
            d.tier = tier;
            return d;
        }

        /// <summary>A care article: six pieces in a cardboard display tray, <paramref name="price"/> for the tray.</summary>
        static ItemDef Cr(string name, PM model, int price, int rep, float markup, CareUse use, float strength, string desc)
        {
            var d = Add(name, ItemCat.Care, model, price, rep, 0, desc);
            d.units = 6;
            d.markup = markup;
            d.use = use;
            d.strength = strength;
            return d;
        }

        static ItemDef Tl(string name, ToolId t, int tier, int price, int rep, string desc)
        {
            var d = Add(name, ItemCat.Tool, PM.None, price, rep, 0, desc);
            d.tool = t;
            d.tier = tier;
            return d;
        }

        static ItemDB()
        {
            // ---------------- equipment
            Eq("Drip-Hang Filter", EquipType.Filter, 1, PM.FilterHOB, 60, 0, "Hang-on-back filter. Gurgles politely.");
            Eq("AquaFlow Canister", EquipType.Filter, 2, PM.FilterCanister, 180, 2, "Big canister filter. Quiet and thirsty.");
            Eq("Hydro-Turbo 3000", EquipType.Filter, 3, PM.FilterTurbo, 520, 5, "Industrial grade. Can filter a swimming pool. Or a soup.");
            Eq("Basic Heater 50W", EquipType.Heater, 1, PM.HeaterBasic, 35, 0, "Keeps tropical fish tropical.");
            Eq("Smart Heater", EquipType.Heater, 2, PM.HeaterSmart, 120, 2, "Has an app. The app has ads.");
            Eq("Titanium Heater", EquipType.Heater, 3, PM.HeaterTitan, 340, 5, "Indestructible. Probably.");
            Eq("LED Light Bar", EquipType.Light, 1, PM.LightBar, 45, 0, "Simple white LED bar.");
            Eq("Full Spectrum LED", EquipType.Light, 2, PM.LightSpectrum, 150, 2, "Makes plants grow and colours pop.");
            Eq("Reef Light Pro", EquipType.Light, 3, PM.LightReef, 450, 5, "Blue-white reef light. Corals love it.");
            Eq("Air Pump", EquipType.AirPump, 1, PM.AirPump, 25, 0, "Bzzzzzzzzzzzz.");
            Eq("Whisper Air Pump", EquipType.AirPump, 2, PM.AirPumpSilent, 90, 3, "bzzz.");
            Eq("Protein Skimmer", EquipType.Skimmer, 2, PM.Skimmer, 260, 3, "Saltwater only. Makes gross brown foam. Professional.").W(Water.Salt);

            // ---------------- plants
            Add("Java Fern", ItemCat.Plant, PM.JavaFern, 12, 0, 3, "Unkillable classic.").W(Water.Fresh).Th("nature");
            Add("Anubias", ItemCat.Plant, PM.Anubias, 14, 0, 3, "Broad dark leaves. Slow and steady.").W(Water.Fresh).Th("nature");
            Add("Amazon Sword", ItemCat.Plant, PM.AmazonSword, 18, 0, 4, "Big centerpiece plant.").W(Water.Fresh).Th("nature");
            Add("Vallisneria", ItemCat.Plant, PM.Vallisneria, 10, 0, 3, "Long ribbon grass.").W(Water.Fresh).Th("nature");
            Add("Moss Ball", ItemCat.Plant, PM.MossBall, 8, 0, 2, "A fuzzy green ball. Named Kevin.").W(Water.Fresh).Th("zen");
            Add("Red Ludwigia", ItemCat.Plant, PM.RedLudwigia, 22, 1, 5, "Red stems for contrast.").W(Water.Fresh).Th("nature");
            Add("Carpet Grass", ItemCat.Plant, PM.CarpetGrass, 16, 1, 3, "A tiny lawn. No mowing.").W(Water.Fresh).Th("zen");
            Add("Plastic Plant", ItemCat.Plant, PM.PlasticPlant, 5, 0, 1, "Fake. Fish can tell. They judge you.").Th("goofy");
            Add("Giant Kelp", ItemCat.Plant, PM.Kelp, 24, 1, 4, "Tall swaying kelp.").W(Water.Salt).Th("reef");
            Add("Sea Fan", ItemCat.Plant, PM.SeaFan, 40, 2, 5, "Delicate purple fan.").W(Water.Salt).Th("reef");
            Add("Brain Coral", ItemCat.Plant, PM.BrainCoral, 65, 2, 6, "Smarter than some customers.").W(Water.Salt).Th("reef");
            Add("Staghorn Coral", ItemCat.Plant, PM.Staghorn, 55, 2, 6, "Branchy pink coral.").W(Water.Salt).Th("reef");
            Add("Anemone", ItemCat.Plant, PM.Anemone, 45, 1, 5, "Clownfish's favourite couch.").W(Water.Salt).Th("reef");
            Add("Mushroom Coral", ItemCat.Plant, PM.MushroomCoral, 35, 1, 4, "Glowing discs.").W(Water.Salt).Th("reef");
            Add("Aqua Cactus", ItemCat.Plant, PM.CactusPlant, 30, 3, 4, "Nobody knows how this works.").Th("goofy");

            // ---------------- rocks & wood
            Add("Lava Rock", ItemCat.Decor, PM.LavaRock, 10, 0, 2, "Porous and dramatic.").Th("nature");
            Add("River Stones", ItemCat.Decor, PM.RiverStone, 8, 0, 2, "Smooth pebble pile.").Th("zen");
            Add("Slate Stack", ItemCat.Decor, PM.SlateStack, 20, 0, 3, "Stacked slate cave.").Th("zen");
            Add("Live Rock", ItemCat.Decor, PM.LiveRock, 35, 1, 4, "Full of tiny critters.").W(Water.Salt).Th("reef");
            Add("Arch Rock", ItemCat.Decor, PM.ArchRock, 40, 2, 5, "Fish swim through it. Very cool.").Th("nature");
            Add("Driftwood", ItemCat.Decor, PM.Driftwood, 25, 0, 4, "Twisty old wood.").Th("nature");
            Add("Spiderwood", ItemCat.Decor, PM.Spiderwood, 35, 1, 5, "Spooky branches.").Th("spooky");

            // ---------------- ornaments
            Add("Sand Castle", ItemCat.Decor, PM.Castle, 45, 0, 5, "A castle for the fish king.").Th("fantasy");
            Add("Pirate Shipwreck", ItemCat.Decor, PM.ShipWreck, 80, 1, 7, "Arrr. Sunk on purpose.").Th("pirate");
            Add("Bubbling Treasure Chest", ItemCat.Decor, PM.TreasureChest, 50, 0, 6, "Opens and burps bubbles.").Th("pirate");
            Add("Deep Sea Diver", ItemCat.Decor, PM.Diver, 30, 0, 4, "He's been down there a while.").Th("pirate");
            Add("Skull", ItemCat.Decor, PM.Skull, 20, 0, 3, "Totally fake. Probably.").Th("spooky");
            Add("Rubber Duck", ItemCat.Decor, PM.RubberDuck, 6, 0, 2, "Floats on top, always. Squeaks when the net bumps into it.").Th("goofy");
            Add("Tiny Toilet", ItemCat.Decor, PM.Toilet, 25, 1, 3, "For the fish who has everything.").Th("goofy");
            Add("Pineapple House", ItemCat.Decor, PM.PineappleHouse, 55, 1, 6, "Under the sea. Rent is cheap.").Th("goofy");
            Add("Stone Head", ItemCat.Decor, PM.Moai, 70, 2, 6, "He sees everything.").Th("fantasy");
            Add("Garden Gnome", ItemCat.Decor, PM.Gnome, 18, 0, 3, "Escaped from a garden.").Th("goofy");
            Add("Sunken Columns", ItemCat.Decor, PM.Columns, 60, 2, 6, "Ancient fish civilisation.").Th("fantasy");
            Add("Mini Lighthouse", ItemCat.Decor, PM.Lighthouse, 75, 3, 6, "Its light actually spins.").Th("pirate");
            Add("Bubble Volcano", ItemCat.Decor, PM.Volcano, 65, 2, 6, "Erupts bubbles. Not lava. Usually.").Th("fantasy");
            Add("Tiny Sofa", ItemCat.Decor, PM.TinySofa, 30, 1, 4, "For the lazy fish.").Th("goofy");
            Add("'DO NOT TAP' Sign", ItemCat.Decor, PM.DoNotTapSign, 12, 0, 2, "Tap it. We dare you.").Th("goofy");
            Add("Golden Fish Statue", ItemCat.Decor, PM.GoldStatue, 400, 5, 10, "Pure luxury. 100% plated.").Th("luxury");
            Add("Crashed UFO", ItemCat.Decor, PM.UFO, 150, 4, 8, "The aliens moved out.").Th("scifi");
            Add("Sunken Car", ItemCat.Decor, PM.SunkenCar, 120, 3, 6, "Still has 2 years of warranty.").Th("goofy");
            Add("Clawfoot Bathtub", ItemCat.Decor, PM.Bathtub, 90, 3, 6, "Bath inside a bath.").Th("luxury");
            Add("Retro Game Console", ItemCat.Decor, PM.GameConsole, 60, 2, 5, "Press start to swim.").Th("scifi");
            Add("Tombstone", ItemCat.Decor, PM.Tombstone, 22, 1, 3, "R.I.P. Bubbles.").Th("spooky");
            Add("Creepy Doll", ItemCat.Decor, PM.CreepyDoll, 15, 4, 2, "It moved. It definitely moved.").Th("spooky");

            // ---------------- supplies
            Add("Sea Salt Mix", ItemCat.Supply, PM.SaltBag, 15, 0, 0, "Turns tap water into ocean. Needed to fill saltwater tanks (1 bag = 1 tank).");
            Add("Spare Parts Kit", ItemCat.Supply, PM.NewPart, 20, 0, 0, "Gears, seals and impellers to repair broken equipment at the bench.");
            Add("Fish Food Deluxe", ItemCat.Supply, PM.None, 10, 0, 0, "Happy fish sell for more.");

            // ---------------- tools
            // (the magnet scraper is gone: its first upgrade is bought back when an old save loads, the second is a brush now)
            RetiredScraper = Add("Turbo Scraper", ItemCat.Part, PM.None, 150, 1, 0, "Discontinued.").Hide().id;
            Tl("Diamond Brush", ToolId.Brush, 3, 600, 4, "Diamond-tipped bristles. Algae inside the glass comes off like butter.");
            Tl("Mega Sponge", ToolId.Sponge, 2, 120, 1, "Twice the muscle, and it soaks up two and a half times as much before it only smears.");
            Tl("Gravel Vac XL", ToolId.GravelVac, 2, 200, 2, "Wider nozzle, more suck.");
            Tl("Nano Gravel Vac", ToolId.GravelVac, 3, 700, 5, "Sucks up dirt from another dimension.");
            Tl("Wire Brush", ToolId.Brush, 2, 140, 2, "Stiff bristles for stubborn algae.");
            Tl("Mega Hose", ToolId.Hose, 2, 180, 2, "Pumps twice as fast.");
            Tl("Pro Net", ToolId.Net, 2, 160, 2, "Bigger net: holds 6 fish. Faster swings. Fish fear it.");
            Tl("Pressure Washer", ToolId.Washer, 1, 900, 3, "BLASTS grime off decor and equipment. Also off friends.");
            Tl("Pressure Washer MK2", ToolId.Washer, 2, 2200, 6, "More pressure. More blasting.");

            // ---------------- tanks (delivered flat-packed)
            TankNano = Add("Nano Cube Tank", ItemCat.Tank, PM.TankBox, 90, 0, 0, "60 cm of pure potential. Holds a handful of small fish.").id;
            TankStd = Add("Standard Tank", ItemCat.Tank, PM.TankBox, 220, 1, 0, "The classic living-room tank with cabinet.").id;
            TankBig = Add("Big Display Tank", ItemCat.Tank, PM.TankBox, 650, 3, 0, "Shoppers love big tanks. Big tanks love shoppers.").id;
            TankReef = Add("Reef Showcase Tank", ItemCat.Tank, PM.TankBox, 1500, 5, 0, "Chrome frame, deep water, saltwater ready.").id;
            // ---------------- misc world props (not sold)
            Bucket = Add("Fish Bucket", ItemCat.Part, PM.Bucket, 0, 0, 0, "Temporary fish hotel. Press E with a full net to drop fish in.").Hide().id;
            Package = Add("Package", ItemCat.Part, PM.Package, 0, 0, 0, "Press E to open.").Hide().id;
            FishBag = Add("Fish Bag", ItemCat.Part, PM.FishBag, 0, 0, 0, "Fish to go. Hold it and press E on a tank to release.").Hide().id;
            Boot = Add("Old Boot", ItemCat.Part, PM.Boot, 0, 0, 0, "Junk. Throw it in the trash.").Hide().id;
            Can = Add("Soda Can", ItemCat.Part, PM.SodaCan, 0, 0, 0, "Junk. Throw it in the trash.").Hide().id;
            Sock = Add("Lost Sock", ItemCat.Part, PM.Sock, 0, 0, 0, "Junk. How did this get in here?").Hide().id;
            // ---------------- appended later: keep new items at the end so saved item ids stay valid
            // gravel bags: new shop tanks come bare, and some jobs swap the gravel
            string[] gn = { "River Gravel", "Fine Sand", "Black Gravel", "Neon Gravel", "White Reef Sand", "Plant Soil" };
            string[] gd = { "Classic brown-grey mix. One bag covers a tank floor.", "Soft golden sand. Bottom dwellers love it.", "Dark and dramatic. Makes fish colours pop.",
                            "Pink, blue and lime. Very tasteful.", "Bright white sand for reef tanks.", "Dark nutrient soil for planted tanks." };
            int[] gp = { 25, 30, 35, 30, 40, 35 }, gr = { 0, 0, 1, 1, 2, 2 };
            for (int i = 0; i < 6; i++)
            {
                var g = Add(gn[i], ItemCat.Tank, (PM)((int)PM.GravelRiver + i), gp[i], gr[i], 0, gd[i] + " Pour it into an empty tank.");
                g.substrate = i;
                if (i == 0) GravelFirst = g.id;
            }

            // workshop
            TableCase = Add("Pro Cleaning Table", ItemCat.Tank, PM.TableCase, 240, 1, 0,
                "A folding work table in a very fancy suitcase. Unfold it [F], clamp a dirty ornament in the gimbal and scrub it from every angle, twice as fast as by hand.").id;
            CleanTable = Add("Cleaning Table", ItemCat.Part, PM.CleanTable, 0, 0, 0, "Put a dirty ornament on it, then work at it with E.").Hide().id;
            Creation = Add("Creation", ItemCat.Decor, PM.Creation, 0, 0, 0, "Handmade at the Decor Studio.").Hide().id;
            // Glass Act: a tank built to order (content = the packed spec, see PackSpec)
            CustomTank = Add("Custom Tank", ItemCat.Tank, PM.TankBox, 0, 0, 0, "Built to order at Glass Act. Open the box on your shop floor.").Hide().id;
            // crystals and minerals, shells, more corals and rocks
            Add("Amethyst Geode", ItemCat.Decor, PM.Geode, 55, 2, 6, "Cracked open, purple inside. The fish think it's a disco.").Th("fantasy");
            Add("Crystal Cluster", ItemCat.Decor, PM.CrystalCluster, 45, 1, 5, "Glows a little. Nobody knows why.").Th("fantasy");
            Add("Quartz Spire", ItemCat.Decor, PM.QuartzSpire, 30, 0, 4, "A clear crystal tower. Good vibes, apparently.").Th("zen");
            Add("Ore Rock", ItemCat.Decor, PM.MineralRock, 28, 0, 4, "Gold veins and gems. Not real gold. Stop asking.").Th("nature");
            Add("Giant Clam", ItemCat.Decor, PM.ClamShell, 70, 2, 6, "Comes with one (fake) pearl. Mind your fingers.").Th("luxury");
            Add("Conch Shell", ItemCat.Decor, PM.Conch, 16, 0, 3, "Hold it to your ear and you hear... the filter.").Th("nature");
            Add("Scallop Shells", ItemCat.Decor, PM.Scallops, 10, 0, 2, "Three shells from a beach nobody remembers.").Th("nature");
            Add("Starfish", ItemCat.Decor, PM.Starfish, 8, 0, 2, "Dried, plastic and extremely relaxed.").Th("reef");
            Add("Table Coral", ItemCat.Decor, PM.TableCoral, 50, 2, 6, "A flat coral table. Fish hold meetings under it.").W(Water.Salt).Th("reef");
            Add("Tube Coral", ItemCat.Decor, PM.TubeCoral, 42, 1, 5, "Orange tubes with glowing tips.").W(Water.Salt).Th("reef");
            Add("Basalt Columns", ItemCat.Decor, PM.PillarRocks, 34, 1, 5, "Hexagons. Nature's favourite shape.").Th("zen");
            Add("Mossy Boulder", ItemCat.Decor, PM.MossyBoulder, 22, 0, 3, "A rock wearing a green sweater.").Th("nature");
            Add("Whale Bones", ItemCat.Decor, PM.WhaleBones, 60, 3, 6, "A very small whale. Very sad. Very decorative.").Th("spooky");
            Add("Plate Coral", ItemCat.Decor, PM.PlateCoral, 38, 1, 5, "Wavy plates in sunset pink.").W(Water.Salt).Th("reef");
            Add("Finger Coral", ItemCat.Decor, PM.FingerCoral, 34, 1, 4, "Points in every direction at once.").W(Water.Salt).Th("reef");
            Add("Gem Node", ItemCat.Decor, PM.GemNode, 50, 2, 5, "A rock that grew its own jewellery.").Th("fantasy");
            Add("Crystal Shard", ItemCat.Decor, PM.CrystalShard, 26, 0, 3, "Fell off something bigger. Still sparkly.").Th("fantasy");
            Add("Copper Node", ItemCat.Decor, PM.CopperNode, 30, 1, 4, "Green-blue copper ore. Fish don't mine.").Th("nature");
            Add("Sandstone Rock", ItemCat.Decor, PM.Sandstone, 14, 0, 2, "Warm, soft, slightly crumbly.").Th("nature");
            Add("Beast Skull", ItemCat.Decor, PM.BeastSkull, 28, 2, 4, "Something big lived here once.").Th("spooky");
            // ocean decor
            Add("Pirate Ship", ItemCat.Decor, PM.PirateShip, 140, 3, 8, "Three masts, one skull flag and zero crew. The fish took over.").Th("pirate");
            Add("Yellow Submarine", ItemCat.Decor, PM.Submarine, 85, 2, 6, "Periscope up. The guppies are in command now.").Th("scifi");
            Add("Sea Mine", ItemCat.Decor, PM.SeaMine, 35, 1, 4, "Disarmed. Probably. Please don't tap the glass.").Th("spooky");
            Add("Underwater Base", ItemCat.Decor, PM.SeaBase, 160, 4, 8, "Domes, tubes and tiny lights. A research station for very small scientists.").Th("scifi");
            Add("Old Sea Chest", ItemCat.Decor, PM.OldChest, 30, 0, 4, "Barnacles included. The treasure was spent in 1712.").Th("pirate");
            Add("Sunken Rowboat", ItemCat.Decor, PM.Rowboat, 40, 1, 4, "Someone rowed too far. Fish love the shade under it.").Th("pirate");
            Add("Buoy", ItemCat.Decor, PM.Buoy, 20, 0, 3, "Marks the spot. The spot is your tank.").Th("goofy");
            Add("Reef Coral", ItemCat.Decor, PM.ReefCoral, 48, 2, 6, "A tall branching coral. Every fish wants the top floor.").W(Water.Salt).Th("reef");
            Add("Coral Sprig", ItemCat.Decor, PM.CoralSprig, 22, 0, 3, "A little coral bush for the corners.").W(Water.Salt).Th("reef");
            Add("Sea Grass", ItemCat.Decor, PM.SeaGrass, 18, 0, 3, "Long green blades that sway in the filter current.").Th("nature");
            // the tiny diver's own tool: the pickaxe everyone starts with, the drill is the upgrade
            Tl("Mini Drill", ToolId.Pickaxe, 2, 260, 2, "For tiny divers: a pocket drill that grinds lime crust away three times faster than the pickaxe.");
            // mid-game sponge upgrade: two magnetic pads, one on each side of the pane
            Tl("Magnet Sponge", ToolId.Sponge, 3, 560, 5, "A second pad rides along inside the tank, held on by a magnet: every stroke cleans the outside AND the inside of the glass.");
            // outdoor pond gear: weatherproof, big, and far too ugly for a living room
            Eq("Pond Box Filter", EquipType.Filter, 1, PM.PondFilter, 150, 1, "A green box full of sponges that sits on the edge of a garden pond and pours clean water back in. Ponds only.").Pd();
            Eq("UV Pond Filter", EquipType.Filter, 2, PM.PondFilterUV, 420, 3, "Pond filter with a UV clarifier that zaps green water clear. Ponds only.").Pd();
            Eq("Pond Aerator", EquipType.AirPump, 1, PM.PondAirPump, 80, 1, "Weatherproof air pump with two air stones on long lines. Ponds only.").Pd();
            Eq("Koi Air Station", EquipType.AirPump, 2, PM.PondAirPumpPro, 240, 3, "Four air stones, a rain hood and a hum you can feel in your teeth. Koi love it. Ponds only.").Pd();
            // shelves you put up yourself: a flat pack each, and the hidden standing shelf it turns into
            Add("Flatfisk Shelf", ItemCat.Tank, PM.ShelfBoxSmall, 45, 0, 0, "A small oak shelf with six spots for fish care. Tools included, patience not.");
            Add("Flatfisk Tower", ItemCat.Tank, PM.ShelfBoxTall, 80, 1, 0, "A tall white shelf with eight spots that fits into every corner. Even the one with the draught.");
            Add("Flatfisk Big Fish", ItemCat.Tank, PM.ShelfBoxFish, 130, 2, 0, "A shelf shaped like a fish that swallowed a shelf. Six spots, two googly eyes.");
            Add("Small Shelf", ItemCat.Part, PM.ShelfSmall, 0, 0, 0, "Six spots for things you sell.").Hide();
            Add("Tower Shelf", ItemCat.Part, PM.ShelfTall, 0, 0, 0, "Eight spots for things you sell.").Hide();
            Add("Big Fish Shelf", ItemCat.Part, PM.ShelfFish, 0, 0, 0, "Six spots for things you sell. It watches your customers.").Hide();
            // fish care by the tray: put it on a sales shelf, customers buy it piece by piece
            Cr("Sunny Flakes", PM.CareFlakes, 24, 0, 1.6f, CareUse.Feed, 0.3f, "Flake food in a tin. Smells like a harbour at noon. Fish adore it.");
            Cr("Guppy Gummies", PM.CareGummies, 18, 0, 1.75f, CareUse.Feed, 0.2f, "Chewy treats shaped like smaller fish. Nobody has told the guppies.");
            Cr("Sinky Pellets", PM.CarePellets, 27, 0, 1.6f, CareUse.Feed, 0.35f, "They sink. That is the whole idea, and it is a good one.");
            Cr("Clear-O Conditioner", PM.CareConditioner, 36, 0, 1.6f, CareUse.Clear, 0.45f, "One capful and tap water stops being rude to fish.");
            Cr("Algae Wafers", PM.CareWafers, 30, 1, 1.6f, CareUse.Feed, 0.35f, "Crunchy green discs for bottom feeders with standards.");
            Cr("Betta Bites", PM.CareBites, 30, 1, 1.65f, CareUse.Feed, 0.35f, "For the angry little man in your life.");
            Cr("Filter Sponges", PM.CareSponges, 24, 1, 1.7f, CareUse.Clear, 0.3f, "Two spare sponges for the filter. Please don't do the dishes with them.");
            Cr("Friendly Bacteria", PM.CareBacteria, 42, 2, 1.6f, CareUse.Clear, 0.7f, "Billions of tiny employees who clean your water and never ask for a raise.");
            Cr("Water Test Kit", PM.CareTest, 54, 2, 1.6f, CareUse.Test, 0f, "Drip, shake, compare colours, pretend to understand the chart.");
            Cr("Kelp Me Grow", PM.CarePlant, 36, 2, 1.65f, CareUse.None, 0f, "Plant food. Stronger leaves, greener greens, happier hiding places.");
            Cr("Frozen Shrimp", PM.CareShrimp, 48, 3, 1.6f, CareUse.Feed, 0.6f, "Shrimp in ice cubes. Do not put these in a drink. Again.");
            Cr("Air Stones", PM.CareStones, 30, 3, 1.7f, CareUse.None, 0f, "Stones that make bubbles. Geology has peaked.");
            Cr("Dr. Gill's Tonic", PM.CareTonic, 66, 4, 1.65f, CareUse.Heal, 0.7f, "Cures the sniffles, the wobbles and most kinds of Monday.");
            Cr("Healing Salt", PM.CareSalt, 42, 4, 1.65f, CareUse.Heal, 0.4f, "A spa day for fish with an itch.");
            Cr("Vita-Fin Drops", PM.CareVitamins, 60, 5, 1.65f, CareUse.Heal, 0.55f, "Shinier scales in two weeks or your fish back.");
            // more floors for the bottom of a tank, and the backdrops (see FloorArt and BackArt, docs/BACKDROPS.md)
            for (int i = 0; i < 6; i++) floorItem[i] = GravelFirst + i;
            for (int i = 6; i < FloorArt.Land; i++)
            {
                var fd = FloorArt.Get(i);
                var g = Add(fd.name, ItemCat.Tank, (PM)((int)PM.FloorCoral + i - 6), fd.price, fd.level, 0, fd.desc);
                g.substrate = i;
                floorItem[i] = g.id;
            }
            for (int i = 0; i < BackArt.Land; i++)
            {
                var bd = BackArt.Get(i);
                var g = i == 0 ? Add("Bare Glass Kit", ItemCat.Tank, PM.BackClear, 5, 0, 0, "Takes the old backdrop down. Just glass, very modern.")
                    : Add(bd.name, ItemCat.Tank, (PM)((int)PM.BackClear + i), bd.price, bd.level, 0, bd.desc);
                g.backdrop = i;
                backItem[i] = g.id;
            }
            SaltMix = ByModel(PM.SaltBag).id;
            SpareParts = ByModel(PM.NewPart).id;
            Terra();
            Scapes();
            Vivs();
            Playtest();
            Vet();
            Rooms();
            Dexies();
            Nursery();
        }

        /// <summary>What came with the owner's playtest of 2026-12-25. (Behind the vivariums: saves store ids by position.)</summary>
        static void Playtest()
        {
            var D = ItemCat.Decor;
            // ---------------- drink pots
            Add("Pebble Sip Bowl", D, PM.TSipBowl, 9, 0, 3, "A little drink for a little throat. Refills are on the house.").Th("desert").Ld();
            Add("Frog Fountain", D, PM.TFrogSip, 26, 1, 5, "A frog holding a bowl. The real frogs find it a bit much.").Th("goofy").Ld();
            Add("Sip Bottle", D, PM.TDripBottle, 16, 0, 4, "Hangs on its own stand and gives one drop per lick. Oddly satisfying to watch.").Th("tropic").Ld();
            Dustpan = Add("Full Dustpan", ItemCat.Part, PM.TDustpan, 0, 0, 0, "Yesterday's floor. Off to the trash can with it.").Hide().id;
            // ---------------- the bucket's big brother
            TravelTank = Tl("Travel Tank", BucketTool, 2, 240, 2,
                "Your bucket grows up: a little glass tank with a handle and a lid. Carries twice the water, and nothing spills when you throw it.").id;
        }

        /// <summary>The vet's case and its six remedies (docs/VET.md). Not for sale: Dr. Gill lends them out for treatment jobs.</summary>
        static void Vet()
        {
            VetCase = Add("Vet's Case", ItemCat.Part, PM.VetCase, 0, 0, 0, "Six remedies, and a chart in the lid that says which one is for what. Property of Dr. Gill.").Hide().Ld().id;
            Vt(PM.VetDrops, "Blue drops for the water. One bottle treats the whole tank.");
            Vt(PM.VetJar, "Sprinkle it into the water. Smells of hospital.");
            Vt(PM.VetSyringe, "Strong bones by the millilitre. No needle, promise.");
            Vt(PM.VetSoak, "A lukewarm soak that loosens old skin. Do not pull!");
            Vt(PM.VetSpray, "A fine purple mist against fungus.");
            Vt(PM.VetGel, "Dab it on. The frog will look at you. That's normal.");
        }

        /// <summary>Pictures, plants, rugs and curiosities for your own shop (the list: RoomItems).</summary>
        static void Rooms()
        {
            RoomItems.Fill();
            foreach (var r in RoomItems.All)
            {
                var d = Add(r.name, ItemCat.Room, r.m, r.price, r.level, 0, r.desc);
                r.id = d.id;
                if (r.price == 0) d.Hide(); // (Great-Uncle Barnaby can't be bought)
            }
        }

        /// <summary>What the Fishdex gives away for a growing collection. No shop has them.</summary>
        static void Dexies()
        {
            var D = ItemCat.Decor;
            Add("The Golden Guppy", D, PM.DexGuppy, 260, 0, 10, "Awarded for outstanding services to small fish. It is hollow, but so are most awards.").Th("luxury").Hide();
            Add("Giant Pearl", D, PM.DexPearl, 420, 0, 12, "Found by a collector, given to a collector. The clam is still a little cross about it.").Th("reef").Hide();
            Add("Galaxy in a Bowl", D, PM.DexGlobe, 480, 0, 13, "Contains one medium-sized galaxy. Do not shake. Somebody lives there.").Th("scifi").Hide();
            Add("Family Tree", D, PM.DexHelix, 520, 0, 13, "Two strands, a pearl for every generation, and one uncle nobody talks about.").Th("luxury").Hide();
        }

        /// <summary>Terrarium families: the nest somebody left overnight, and the machine that hatches it.</summary>
        static void Nursery()
        {
            EggNest = Add("Nest", ItemCat.Part, PM.EggNest, 0, 0, 0, "Warm, soft and full of surprises. It wants to go into an incubator. Do not juggle.").Hide().Ld().id;
            Incubator = Add("Incubator", ItemCat.Tank, PM.Incubator, 160, 2, 0,
                "For the eggs of your terrarium animals. Put them under the dome, turn the dial until they wobble with joy, sleep twice. Not for breakfast.").Ld().id;
        }

        public static int EggNest, Incubator;

        static void Vt(PM m, string desc)
        {
            var a = Ailments.CuredBy(m);
            remedy[(int)a] = Add(Ailments.Get(a).brew, ItemCat.Part, m, 0, 0, 0, desc).Hide().Ld().id;
        }

        public static int VetCase;
        static readonly int[] remedy = new int[(int)Ailment.Count];
        /// <summary>The remedy from the vet's case that helps against this illness.</summary>
        public static int Remedy(Ailment a) => remedy[(int)a];

        /// <summary>The vivariums: pieces for the shore, the pump, tanks with a pool in them (docs/VIVARIUMS.md).</summary>
        static void Vivs()
        {
            foreach (var r in VivItems.All) Add(r.name, r.plant ? ItemCat.Plant : ItemCat.Decor, r.m, r.price, r.level, r.beauty, r.desc).Th(r.theme).W(Water.Land).Ld().viv = true;
            Eq("Pool Pump", EquipType.AirPump, 1, PM.TPoolPump, 70, 0, "Cleans a vivarium's pool and carries the water up to the top of the rocks. Then gravity does the pretty part.").W(Water.Land)
                .Ld().viv = true;
            Eq("Stream Machine", EquipType.AirPump, 2, PM.TRiverPump, 280, 3, "Twice the current, half the noise, and a display with bars on it. Nobody knows what the bars mean.").W(Water.Land)
                .Ld().viv = true;
            TankBrook = Add("Brook Vivarium", ItemCat.Tank, PM.TankBox, 380, 1, 0, "Forest floor behind, a little pool in front. Just add water. This time you really should.").Ld().id;
            TankSwamp = Add("Mangrove Vivarium", ItemCat.Tank, PM.TankBox, 640, 3, 0, "A mud bank on one side, a warm brackish lagoon on the other. Fill it with the SALT hose: half sea, half river.")
                .Ld().id;
            foreach (int id in new[] { TankBrook, TankSwamp }) Get(id).viv = true;
            TankShores = Add("Riverbank Vivarium", ItemCat.Tank, PM.TankBox, 1650, 6, 0, "Two metres of rainforest with a river through it. Ask your floor first.").Ld().id;
            Get(TankShores).viv = true;
        }

        public static int TankBrook, TankSwamp, TankShores;

        /// <summary>The aquascapes: their pieces, floors and backdrops (docs/AQUASCAPES.md).</summary>
        static void Scapes()
        {
            foreach (var r in ScapeItems.All)
            {
                var d = Add(r.name, r.plant ? ItemCat.Plant : ItemCat.Decor, r.m, r.price, r.level, r.beauty, r.desc).Th(r.theme);
                if (r.land) d.W(Water.Land).Ld();
                else if (r.plant) d.W(r.water);
            }
            for (int i = FloorArt.AquaSand; i <= FloorArt.BlackEarth; i++)
            {
                var fd = FloorArt.Get(i);
                var g = Add(fd.name, ItemCat.Tank, (PM)((int)PM.FAquaSand + i - FloorArt.AquaSand), fd.price, fd.level, 0, fd.desc);
                if (FloorArt.IsLand(i)) g.Ld();
                g.substrate = i;
                floorItem[i] = g.id;
            }
            for (int i = BackArt.LightScreen; i <= BackArt.BlackFilm; i++)
            {
                var bd = BackArt.Get(i);
                var g = Add(bd.name, ItemCat.Tank, (PM)((int)PM.WLightScreen + i - BackArt.LightScreen), bd.price, bd.level, 0, bd.desc);
                if (BackArt.IsLand(i)) g.Ld();
                g.backdrop = i;
                backItem[i] = g.id;
            }
        }

        /// <summary>Everything for terrariums (docs/TERRARIUMS.md). New things go to the end of this list: it is the end of the
        /// catalogue.</summary>
        static void Terra()
        {
            const Water L = Water.Land;
            const ItemCat D = ItemCat.Decor, P = ItemCat.Plant;
            // ---------------- heat from above, ultraviolet light, rain
            Eq("Heat Lamp", EquipType.Heater, 1, PM.THeatLamp, 40, 0, "A warm spot to lie under. Lizards call it 'the office'.").W(L).Ld();
            Eq("Ceramic Heater", EquipType.Heater, 2, PM.TCeramicHeater, 130, 2, "All the heat, none of the light. For people whose gecko likes to sleep in.").W(L).Ld();
            Eq("Solar Flood 9000", EquipType.Heater, 3, PM.TSolarFlood, 360, 5, "A slice of the Sahara with a thermostat. Do not tan under it.").W(L).Ld();
            Eq("UV Strip", EquipType.Light, 1, PM.TUVStrip, 50, 0, "Ultraviolet light, so bones stay bones. Goes across the lid.").W(L).Ld();
            Eq("UV Twin Tube", EquipType.Light, 2, PM.TUVTwin, 160, 2, "Two tubes: one for the lizard, one for the plants.").W(L).Ld();
            Eq("Sun Deck Pro", EquipType.Light, 3, PM.TSunDeck, 460, 5, "Sunrise, noon and sunset at the push of a button. Birdsong costs extra.").W(L).Ld();
            Eq("Drip Bottle", EquipType.Filter, 1, PM.TDripper, 45, 0, "Drip. Drip. Drip. Chameleons only drink from leaves, and this one is very patient.").W(L).Ld();
            Eq("Misting System", EquipType.Filter, 2, PM.TMistSystem, 190, 2, "Two nozzles, one timer, no more spraying at six in the morning.").W(L).Ld();
            Eq("Rainmaker", EquipType.Filter, 3, PM.TRainMaker, 540, 5, "Fog on the ground, rain from above. The rainforest, only without the bus ride.").W(L).Ld();
            // ---------------- plants
            Add("Bromeliad", P, PM.TBromeliad, 18, 0, 5, "A pink rosette with its own swimming pool in the middle. Dart frogs book months ahead.").W(L).Th("tropic").Ld();
            Add("Golden Pothos", P, PM.TPothos, 12, 0, 3, "Grows out of every pot, over every rock and, given time, into your car.").W(L).Th("tropic").Ld();
            Add("Boston Fern", P, PM.TFern, 14, 0, 4, "Soft, green and constantly thirsty.").W(L).Th("tropic").Ld();
            Add("Snake Plant", P, PM.TSnakePlant, 16, 0, 4, "Contains no snake. Unless yours is behind it.").W(L).Th("savanna").Ld();
            Add("Aloe", P, PM.TAloe, 14, 0, 4, "Pointy, but good for sunburn. The bearded dragon has no comment.").W(L).Th("desert").Ld();
            Add("Barrel Cactus", P, PM.TBarrelCactus, 18, 0, 4, "The only plant here that defends itself.").W(L).Th("desert").Ld();
            Add("Prickly Pear", P, PM.TPricklyPear, 22, 1, 5, "Tortoises eat it with the spines on. Respect.").W(L).Th("desert").Ld();
            Add("Air Plant", P, PM.TAirPlant, 12, 1, 3, "Needs no soil and no attention, just a branch and some compliments.").W(L).Th("tropic").Ld();
            Add("Monstera", P, PM.TMonstera, 28, 1, 5, "Big leaves with holes in them. That's how it comes, please don't return it.").W(L).Th("tropic").Ld();
            Add("Moth Orchid", P, PM.TOrchid, 34, 2, 6, "Elegant for eleven months, a stick for one.").W(L).Th("tropic").Ld();
            Add("Moss Cushion", P, PM.TMoss, 10, 0, 3, "Holds water like a sponge. Named Kevin the Second.").W(L).Th("tropic").Ld();
            Add("Pitcher Plant", P, PM.TPitcher, 40, 3, 6, "A jug of digestive juice with a lid. Serves flies.").W(L).Th("tropic").Ld();
            Add("Venus Flytrap", P, PM.TFlytrap, 26, 2, 5, "Snaps at crickets. Your gecko considers this unfair competition.").W(L).Th("tropic").Ld();
            Add("Jade Tree", P, PM.TJade, 24, 1, 5, "A tree for people without room for a tree.").W(L).Th("desert").Ld();
            Add("Savanna Grass", P, PM.TSavannaGrass, 10, 0, 3, "Dry on purpose. Rustles dramatically when a python walks through. Slides. Whatever.").W(L).Th("savanna").Ld();
            // ---------------- caves, branches, rocks, ornaments
            Add("Cork Tunnel", D, PM.TCorkTunnel, 18, 0, 4, "Half a cork oak, hollow. The hottest address in the terrarium.").Th("savanna").Ld();
            Add("Climbing Branch", D, PM.TClimbBranch, 22, 0, 4, "A forked branch with moss on it. Chameleons cross it in under an hour.").Th("tropic").Ld();
            Add("Mopani Root", D, PM.TMopani, 28, 1, 5, "Two-coloured desert wood, sandblasted by actual wind.").Th("savanna").Ld();
            Add("Basking Rocks", D, PM.TBaskRocks, 20, 0, 4, "Flat stones that hold the heat. Put them under the lamp and watch the fight for the top one.").Th("desert").Ld();
            Add("Slate Cave", D, PM.TSlateCave, 24, 0, 4, "Three slabs and a roof. Rent: one cricket.").Th("desert").Ld();
            Add("Water Bowl", D, PM.TWaterBowl, 12, 0, 3, "Looks like rock, holds water. Gets used as a bath, a drink and a toilet, in that order.").Th("savanna").Ld();
            Add("Gecko Hammock", D, PM.THammock, 18, 1, 4, "Hangs between two suction cups. The lizard will never move again.").Th("goofy").Ld();
            Add("Coconut Hide", D, PM.TCoconutHide, 14, 0, 4, "Half a coconut with a door. The other half was the cocktail.").Th("tropic").Ld();
            Add("Sandstone Arch", D, PM.TSandArch, 36, 2, 5, "Carved by wind, sand and a man called Uwe.").Th("desert").Ld();
            Add("Cow Skull", D, PM.TCowSkull, 26, 1, 4, "Every desert needs one. Nobody knows who delivers them.").Th("desert").Ld();
            Add("Jungle Ruin", D, PM.TJungleRuin, 70, 3, 7, "A temple to an ancient gecko. The current gecko agrees with the design.").Th("tropic").Ld();
            Add("Bamboo Poles", D, PM.TBamboo, 16, 0, 4, "For tree frogs who like to sit on something thin and stare.").Th("tropic").Ld();
            Add("Liana", D, PM.TLiana, 18, 1, 4, "A vine to swing on. So far everybody just hangs.").Th("tropic").Ld();
            Add("Glow Mushrooms", D, PM.TMushrooms, 38, 3, 6, "A night light that grew by itself. Not for the salad.").Th("tropic").Ld();
            Add("Termite Mound", D, PM.TTermiteMound, 44, 2, 5, "Air-conditioned tower block. The former tenants moved out. Mostly.").Th("savanna").Ld();
            Add("Leaf Pile", D, PM.TLeafPile, 8, 0, 2, "Somebody is in there. Somebody is always in there.").Th("savanna").Ld();
            Add("Lizard Lounger", D, PM.TBeachChair, 24, 1, 4, "A deck chair with a parasol. Goes under the heat lamp, obviously.").Th("goofy").Ld();
            Add("Campfire", D, PM.TCampfire, 32, 2, 5, "Flickers all night and burns nobody. Ghost stories not included.").Th("goofy").Ld();
            Add("Tiny Tent", D, PM.TTent, 28, 1, 5, "For a gecko who needs a weekend away from the other gecko.").Th("goofy").Ld();
            Add("Pyramid", D, PM.TPyramid, 58, 3, 6, "Built in two hours by a very bored employee. Has a chamber, and a curse on refunds.").Th("desert").Ld();
            Add("Hot Tub", D, PM.THotTub, 90, 4, 8, "Bubbles, a towel and a cocktail. The frog says thank you.").Th("luxury").Ld();
            // ---------------- the carrier, the box of animals from the store, what lies about in there
            Carrier = Add("Critter Carrier", ItemCat.Part, PM.TCarrier, 0, 0, 0, "A dry box with air holes for animals with legs (or none). Press E with an animal in the glove to put it in.").Hide().Ld().id;
            CritterBox = Add("Critter Box", ItemCat.Part, PM.CritterBox, 0, 0, 0, "Animals to go. Hold it and press E on a terrarium to let them out.").Hide().Ld().id;
            Droppings = Add("Droppings", ItemCat.Part, PM.TDroppings, 0, 0, 0, "A small present. Throw it in the trash.").Hide().id;
            ShedSkin = Add("Shed Skin", ItemCat.Part, PM.TShedSkin, 0, 0, 0, "Somebody grew out of this. Throw it in the trash.").Hide().id;
            // ---------------- food and care by the tray
            Cr("Live Crickets", PM.CareCrickets, 24, 0, 1.65f, CareUse.Feed, 0.35f, "Six tubs of chirping. Do not open in the car.").Dt(Diet.Insects);
            Cr("Wiggly Worms", PM.CareWorms, 21, 0, 1.65f, CareUse.Feed, 0.35f, "Mealworms in bran. Protein with a personality.").Dt(Diet.Worms);
            Cr("Tortoise Salad", PM.CareSalad, 18, 0, 1.7f, CareUse.Feed, 0.3f, "Dandelion, clover and a strawberry for the good ones.").Dt(Diet.Salad);
            Cr("Mouse Cookies", PM.CareMice, 36, 1, 1.6f, CareUse.Feed, 0.45f, "Shaped like mice, baked from chicken. Everybody sleeps better this way.").Dt(Diet.Mice);
            Cr("Gecko Nectar", PM.CareNectar, 30, 1, 1.65f, CareUse.Feed, 0.35f, "Mango and passion fruit in little cups. Yes, you may try it. No, not again.").Dt(Diet.Nectar);
            Cr("Calcium Dust", PM.CareCalcium, 36, 2, 1.65f, CareUse.Heal, 0.4f, "Shake the cricket in it. Strong bones, very startled cricket.").Ld();
            Cr("Repti-Tonic", PM.CareRepti, 66, 4, 1.65f, CareUse.Heal, 0.7f, "For stuck sheds, runny noses and general reptile gloom.").Ld();
            // ---------------- enclosures
            TankTerra = Add("Starter Terrarium", ItemCat.Tank, PM.TankBox, 130, 0, 0, "60 cm of dry land with sliding doors and a mesh lid. No water, no problem.").Ld().id;
            TankDesert = Add("Desert Terrarium", ItemCat.Tank, PM.TankBox, 320, 2, 0, "Wide, warm and sandy. Comes with sandstone ledges and room for a very long sunbath.").Ld().id;
            TankRain = Add("Rainforest Tower", ItemCat.Tank, PM.TankBox, 460, 3, 0, "Taller than wide, because tree frogs think in floors.").Ld().id;
            TankPalace = Add("Vivarium Palace", ItemCat.Tank, PM.TankBox, 1400, 6, 0, "Almost two metres of jungle behind glass. Neighbours will talk.").Ld().id;
            // ---------------- floors, walls and posters (FloorArt / BackArt)
            for (int i = FloorArt.Land; i <= FloorArt.Leca; i++)
            {
                var fd = FloorArt.Get(i);
                var g = Add(fd.name, ItemCat.Tank, (PM)((int)PM.TFCoco + i - FloorArt.Land), fd.price, fd.level, 0, fd.desc).Ld();
                g.substrate = i;
                floorItem[i] = g.id;
            }
            for (int i = BackArt.Land; i <= BackArt.SavannaPic; i++)
            {
                var bd = BackArt.Get(i);
                var g = Add(bd.name, ItemCat.Tank, (PM)((int)PM.TWCork + i - BackArt.Land), bd.price, bd.level, 0, bd.desc).Ld();
                g.backdrop = i;
                backItem[i] = g.id;
            }
            CritterMix = Add("Critter Mix", ItemCat.Supply, PM.TCritterMix, 18, 0, 0,
                "Crickets, worms, greens and cookies: one shake and everybody finds something. For terrariums. Do not store next to the biscuits.").Ld().id;
        }

        /// <summary>Which counter of Meta.supplies a supply fills: salt, parts, fish food, critter food.</summary>
        public static int SupplyIdx(int id) => id == SaltMix ? 0 : id == SpareParts ? 1 : id == CritterMix ? 3 : 2;
        /// <summary>Something an animal can drink from in a terrarium.</summary>
        public static bool IsBowl(PM m) => m == PM.TWaterBowl || m == PM.TSipBowl || m == PM.TFrogSip || m == PM.TDripBottle;
        /// <summary>No tool of its own: the upgrade of the fish bucket hangs on this number.</summary>
        public const ToolId BucketTool = (ToolId)40;
        public static int Dustpan, TravelTank;
        public static int CritterMix, Carrier, CritterBox, Droppings, ShedSkin, TankTerra, TankDesert, TankRain, TankPalace;
        /// <summary>What animals travel in: water for fish, a dry carrier for everything with lungs. (One you carry, one you
        /// buy.)</summary>
        public static bool IsBucket(PM m) => m == PM.Bucket || m == PM.TCarrier;
        public static bool IsBag(PM m) => m == PM.FishBag || m == PM.CritterBox;
        public static int BagFor(FishSpecies s) => s != null && s.critter != null ? CritterBox : FishBag;

        static readonly int[] floorItem = new int[FloorArt.Count], backItem = new int[BackArt.Count];
        /// <summary>The sack, mat or crate that holds floor `sub`, and the panel that puts up backdrop `bg`.</summary>
        public static int FloorItem(int sub) => floorItem[Mathf.Clamp(sub, 0, floorItem.Length - 1)];
        public static int BackItem(int bg) => backItem[Mathf.Clamp(bg, 0, backItem.Length - 1)];

        public static int TankNano, TankStd, TankBig, TankReef, Bucket, Package, FishBag, Boot, Can, Sock, SaltMix, SpareParts, GravelFirst, TableCase, CleanTable, Creation, CustomTank,
            RetiredScraper;

        public static IEnumerable<ItemDef> InCat(ItemCat c)
        {
            foreach (var d in All) if (d.cat == c) yield return d;
        }

        public static ItemDef Equip(EquipType t, int tier)
        {
            foreach (var d in All) if (d.cat == ItemCat.Equipment && d.equip == t && d.tier == tier && !d.pond && !d.land) return d;
            foreach (var d in All) if (d.cat == ItemCat.Equipment && d.equip == t && !d.pond && !d.land) return d;
            return null;
        }

        /// <summary>What a device is called in a list: terrarium gear has its own words.</summary>
        public static string EquipName(ItemDef d) => !d.land ? d.equip.ToString()
            : d.equip == EquipType.Heater ? "Heat"
            : d.equip == EquipType.Light ? "UV light"
            : d.equip == EquipType.AirPump ? "Pump"
            : "Rain";

        /// <summary>Terrarium gear: heat (Heater), ultraviolet light (Light), rain and fog (Filter), the pump of a vivarium's pool
        /// (AirPump).</summary>
        public static ItemDef LandEquip(EquipType t, int tier)
        {
            ItemDef any = null;
            foreach (var d in All) if (d.cat == ItemCat.Equipment && d.equip == t && d.land)
            {
                if (d.tier == tier) return d;
                if (any == null) any = d;
            }
            return any;
        }

        /// <summary>Outdoor gear for a garden pond: the best pond model up to that tier (ponds only take Filter / AirPump).</summary>
        public static ItemDef PondEquip(EquipType t, int tier)
        {
            ItemDef best = null;
            int bs = int.MinValue;
            foreach (var d in All)
            {
                if (d.cat != ItemCat.Equipment || d.equip != t || !d.pond) continue;
                int sc = d.tier <= tier ? d.tier : -d.tier; // the highest tier that fits, else the lowest one there is
                if (sc > bs) { bs = sc; best = d; }
            }
            return best;
        }

        public static readonly string[] ToolNames = { "Hands", "Fish Net", "Sponge", "Gravel Vac", "Algae Brush", "Siphon Hose", "Pressure Washer", "Shrink Ray", "Tiny Pickaxe", "Mop",
            "Spray Bottle", "Grabby Glove" };
        public static readonly string[] ToolHints =
        {
            // (keys in [brackets] so In.Prompt can rename them for a gamepad)
            // (a no-break space after a key keeps "[F] pocket" on one line)
            "Pick up, place and carry things.   [RMB] shove",
            "[Hold LMB] at a tank to dip the net in, then chase fish with the mouse ([Scroll] depth).   [E] release   [F] pocket. Swap tools once it's empty.",
            "[Hold LMB] on the glass and scrub (OUTSIDE, equipment). A full one only smears!   [R] wring it out",
            "[Hold LMB] in the gravel and move it around. When it clogs, let go so the gravel drops.",
            "[Hold LMB] on the INSIDE of the glass and scrub with the mouse. Decor: take it out, or shrink in.",
            "Click [LMB] 3x at a tank to pump the siphon, then hold to drain. Fill tanks at the water trailer!",
            "[LMB] BLAST dirt off anything (stronger up close). Do not point at friends. (Point at friends.)",
            "[LMB] zap a friend down to pocket size (zap again to undo). [E] picks them up, [E] at a tank drops them in to clean it from the inside.   Alone: [RMB] at a tank shrinks YOU and dives in.",
            "Tiny divers only: [Hold LMB] at lime crust to hack chunks off until it's gone.",
            "Spilled water? [Hold LMB] on a puddle and wipe it up with the mouse. Only shows up while there's water on the floor.",
            "[Hold LMB] at a terrarium: a bit of rain for everyone who likes it damp. Watch the humidity on the card.",
            "[Hold LMB] at a terrarium to reach in, steer the glove with the mouse. One animal at a time.   [E] let it go   [R] doors"
        };
    }
}

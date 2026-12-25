# Terrariums

Which animals live in terrariums, what they need, what stands in there with them, and what the game made of it (2026-12-23).
Models: [`Tools/blender`](../Tools/blender/README.md). Code: `Data/CritterDB.cs` (animals), `Gameplay/Animals/CritterSim.cs` (how they move), `CritterView.cs` (drawing them),
`Game/World/WorldTerra.cs` (climate, carrier, droppings), `Art/Tanks/TerraView.cs` (glass box, lid, doors, lamps), `Game/Places/TownTerra.cs` (the store, `TerraSets` = what goes together),
`Game/JobsTerra.cs` (jobs), `Gameplay/Tools/ToolsTerra.cs` (spray bottle, glove, doors, thermostat, carrier).

## What the research found

### Three climates
| | Desert and steppe | Woodland and savanna | Rainforest |
|---|---|---|---|
| Classic animals | leopard gecko, bearded dragon, hognose snake, Hermann's tortoise | ball python, corn snake, blue-tongued skink, red-footed tortoise, tarantula | crested, day and tokay gecko, chameleons, dart and tree frogs, tree python |
| Air | 21–32 °C, a basking spot up to 35–43 °C, 25–50 % | 24–32 °C, 40–70 % | 20–33 °C, 60–100 % |
| Box | wide and low, floor space counts | wide, hides at both ends | taller than wide, climbing space counts |
| Floor | desert sand, clay, reptile carpet, paper towels (for young ones), clay pebbles | coconut soil, beech chips, bark | soil over a drainage layer of clay pebbles, moss, leaf litter |
| Wall | sandstone ledges, clay | pressed cork, clay | tree fern (Xaxim), cork, creeping fig, coconut fibre, moss |
| Plants | aloe, cactus, prickly pear, jade tree | snake plant, grasses | bromeliads, pothos, ferns, monstera, orchids, moss |
| Gear | basking lamp and UVB | heat at one end, a big water bowl | rain or mist system, UVB, low heat |

### The numbers behind the species
* **Leopard gecko** 24–32 °C, 30–40 % ([PetSmart][lg]). **Bearded dragon** 21–29 °C with a basking spot of 35–43 °C, UVB is a must ([VCA][bd], [ReptiFiles][bd2]).
* **Crested gecko** 20–24 °C, 50–80 %, sprayed daily ([PetSmart][cg]). **Tokay** 60–80 % ([PetMD][tk]). **Giant day gecko** about 70 %, eats fruit nectar ([BGSU][dg]).
* **Ball python** warm side 29–33, cool side 24–27 °C, 50–60 % ([PetMD][bp]). Corn and hognose snakes 40–50 %.
* **Veiled chameleon** 21–35 °C, dry days and wet nights; drinks drops from leaves, so it needs a dripper ([PetSmart][vc]).
* **Dart frogs** 21–26 °C, 80–100 %, bromeliads with a pool in them ([Reptiles Magazine][df], [plants][df2], [Josh's Frogs][df3]).
* **Redknee tarantula** 21–27 °C, 50–70 %, deep soil and a hide ([The Bio Dude][rk]). **Red-footed tortoise** 50–80 % ([PetSmart][rf]).
* The other species: common keeper values, rounded.

### How a natural terrarium is layered
Clay pebbles for drainage → mesh → soil → leaf litter, then hardscape, then plants, then a clean-up crew of springtails and woodlice
([Exo Terra][ex], [Terrarium Tribe][tt]). Cleaning is a different job than an aquarium's: **droppings and leftovers every day, the water bowl every day, the glass
every week, the floor every few weeks**. The glass gets water spots and dried mist, not algae.

## What the game made of it

* **A terrarium is a dry tank** (`Water.Land`): the same glass, dirt, floor, backdrop, decor, shop and save code as an aquarium, with sliding doors, a mesh lid and
  a dome lamp instead of water. The Filter slot is the **rain**, the Heater slot the **heat lamp**, the Light slot the **UV bar**.
* **68 animals** (28 real species, 34 colour morphs of them, and six that are in no book like this: Disco Chameleon, Frog Prince, Pancake Tortoise, Business Gecko, Baguette
  Python, Tiny T. Rex). Since 2026-12-25 also the **Caravan Tortoise** and the **Viking Dragon**. The odd ones are sold under "Oddities" in FishMart, and now and then one lives in a customer's tank (`World.Oddball`). They walk, climb walls, branches and panes, bask under the lamp, hide, sleep by day or by night, hunt crickets, shoot their tongues, hop, coil
  up, wave, and look at you. The sizes are a touch bigger than life.
* **Climate** (`ClimateTick`): temperature needs a working heat lamp (three tiers = three speeds), damp comes from the rain system, the **spray bottle** (new tool,
  hold [LMB]), a wet floor, a water bowl and plants, and dries out again. Every species has its range; outside it the animal gets poorly (it doesn't die of it), stays pale and won't sell.
  The tank card shows both and what the animals want.
* **Food:** Critter Mix from AquaMart, or trays from the care shelf that fit the diet: crickets, worms, salad, mouse cookies, nectar. Calcium and tonic heal.
* **Droppings and shed skins** appear overnight. Pick them up; shoppers notice.
* **Carrier** instead of the bucket: a closed box with air holes, a floor and a door. **Glove** (new tool, `ToolId.Glove`) → [E] at the carrier → [E] at the terrarium, one animal at a time. Animals that get out run across the floor until somebody
  picks them up.
* **Front doors** ([R], `Cmd.Door` 74): slide open for the glove and shut again. Nobody climbs through the lid or the ceiling (`CritterSim`).
* **Thermostat** (`TankRt.dial`, `Cmd.Dial` 75) at the top left: hold [LMB] and move the mouse until the needle stands in the green field; too far is as wrong as too little.
* **Water bowls** (three) are decor the animals drink from.
* **Sweeping:** the old floor goes out with hand broom and dustpan (`Gameplay/Views/PanView.cs`), and the full pan into the trash can.
* **Shrunk inside** you walk on the ground (`Gameplay/Player/Stroll.cs`) and pick up droppings. Hungry animals may take you for food (`Game/World/WorldSnack.cs`): they stalk, hunt and bite. A bite throws you out, big again, and one arm is off for a while
  (`HurtView`, `Op.Hurt` 52).
* **15 plants, 21 decorations, 13 walls and posters, 10 floors, 9 devices, 7 kinds of food and care, 4 terrariums**, plus made-to-measure ones at Glass Act (switch the designer to
  "Terrarium"). Everything is in AquaMart (tab "Terrarium"), the animals in FishMart and at **Scales & Tails**, the new store on the corner of the Mega Mart car park.
* **Jobs** from level 2: Edna, the dorm, the dentist, the Pembertons, the villa and Dr. Kraken keep terrariums too. No draining; instead: catch the animals into the carrier,
  brush the glass, sift the floor or change it, pick up droppings, scrub decor, replace the lamp, get the climate right, let everybody back in. Setup jobs furnish a bare one.
* Multiplayer: climate, animals, carrier and boxes are server state like everything else (`Op.Climate` 48, `Cmd.Mist` 73).

## Checking it
`-tf_test terra -tf_what animals|sets|items|sizes` (pictures), `shop` (a terrarium from the box to the first night, save and load, phone, designer), `store`, `job` / `setup` (`-tf_loc N -tf_biome 0..2`),
`TF_MODE=terra Tools/lan.sh` (two players).

[lg]: https://www.petsmart.com/learning-center/reptile-care/leopard-gecko-care-guide
[bd]: https://vcahospitals.com/know-your-pet/bearded-dragons-housing
[bd2]: https://reptifiles.com/wp-content/uploads/2026/01/Bearded-Dragon-Care-Sheet-ReptiFiles.pdf
[cg]: https://www.petsmart.com/learning-center/reptile-care/crested-gecko-care-guide
[tk]: https://www.petmd.com/reptile/tokay-gecko-care-sheet
[dg]: https://www.bgsu.edu/arts-and-sciences/biological-sciences/facilities-and-resources/bgsu-herpetarium/animals/reptiles/giant-day-gecko
[bp]: https://www.petmd.com/reptile/ball-python-care-sheet
[vc]: https://www.petsmart.com/learning-center/reptile-care/veiled-chameleon-care-guide
[df]: https://reptilesmagazine.com/how-to-build-a-poison-frog-terrarium
[df2]: https://reptilesmagazine.com/dart-frog-vivarium-plants/
[df3]: https://joshsfrogs.com/blog/plants-in-your-bioactive-dart-frog-vivarium
[rk]: https://www.thebiodude.com/blogs/arachnid-caresheets/mexican-red-knee-tarantula-brachypelma-hamorii-caresheet-and-bioactive-guide
[rf]: https://www.petsmart.com/learning-center/reptile-care/red-footed-tortoise-care-guide
[ex]: https://exo-terra.com/explore/academy/bioactive/how-to-set-up-a-bioactive-terrarium/
[tt]: https://terrariumtribe.com/terrarium-layers/

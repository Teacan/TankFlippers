# Vivariums

Half land, half water, one roof: which animals really share such a tank, what the tank needs, and what the game made of it (2026-12-24).
Models: [`Tools/blender`](../Tools/blender/README.md) (`v_*.py` animals, `s_vivarium.py` pieces, `s_banks.py` whole layouts). Code: `Art/Tanks/VivView.cs` (bank and pool, `VivShape`),
`Art/Tanks/FallView.cs` (running waterfalls), `Data/Community.cs` (who gets along), `Game/World/WorldViv.cs` (pool, pump, harmony), `Game/Scapes.cs` (the nine finished ones),
`Game/JobsTerra.cs` (`MakeViv`), `Game/Places/TownTerra.cs` (`VivDisplay`, the two in Scales & Tails). A plain, dry terrarium: [`TERRARIUMS.md`](TERRARIUMS.md).

## What the research found

"Vivarium" is the word for every box with living things in it; the kind with land **and** water is a paludarium or aqua-terrarium ([Terrarium Tribe][tribe], [Wikipedia][wiki]).
The owner and most players say vivarium, so the game does too.

### How one is built
* The water lies beside the land, not under it: a bank of soil behind a dam of stones or wood, or a false bottom; the shore is pebbled, so that no soil slides into the pool ([Exo Terra][exo], [JBL][jbl]).
* Everybody with legs needs **a way out of the water**: a root, flat stones, a beach. A pump lifts the pool's water to the top of the rocks; the waterfall brings air and damp ([Josh's Frogs][jf]).
* Plants go in three zones: bog plants at the edge (cattail, papyrus, taro, peace lily), leaves and epiphytes on land (bromeliads, orchids, monstera, ferns), floating ones on the pool.

### Who lives with whom
Mix by the same rules as everybody who has done it for long ([Reptiles Magazine][mix], [Amphibian Care][amph]): one climate, one part of the world, about the same size, different floors of the house
(ground, branches, water) or different hours (day, night). **Never** predator and prey, never poisonous skin with other amphibians, and leave loners alone.

| Tank | On land | In the water | Why it works |
|---|---|---|---|
| Crab brook | vampire crabs | cherry shrimp, chili rasboras | two thirds land, one third water; small shrimp and small fast fish are safe, frogs are not ([PetSmart][vc], [zooplus][zoo]) |
| Mangrove lagoon | fiddler crabs, mudskippers | monos (archerfish) | all of them want **brackish** water and warm mud ([Aquarium of the Pacific][aop], [That Pet Place][mud]) |
| Amazon bank | tree frogs, mourning geckos | splash tetras, hatchetfish | frogs sleep in the leaves by day; the splash tetra lays its eggs on leaves **above** the water ([Seriously Fish][splash]) |
| Mountain brook | fire-bellied newts | white cloud minnows | cool, 14–20 °C; the skin of the newt is poison for other amphibians ([Caudata][newt], [PetMD][newt2]) |
| Turtle pond | painted and map turtle | fish that are too big or too fast to be lunch | same size, same sun, one log each |
| Toad marsh | fire-bellied toads | minnows, shrimp | shallow water, islands; never with newts or other frogs ([PetMD][toad]) |
| Basilisk falls | one green basilisk | halfbeaks, swordtails | tall, branches over the water; small lizards would be dinner ([Burpee][bas]). A Chinese water dragon wants to be alone ([PetSmart][dragon]) |
| Emerald canopy | one emerald tree boa | neon tetras, corydoras | it never leaves its branch and doesn't care for fish |
| Poison garden | dart frogs, mourning geckos | chili rasboras | the classic pair: day shift on the ground, night shift on the walls ([Josh's Frogs][dart]) |

## What the game made of it

* **A vivarium is a terrarium with a pool**: `Water.Land` plus `TankSpec.viv` (1 the pool in front, 2 at the side, 3 a stream between two banks, 4 an island) and `spec.brack` (brackish). Its `level` and `murk`
  belong to the pool. `TankRt.Dry` = no pool at all, `TankRt.Wet` = what kind of water is in it. The bank is a height field (`VivShape`), the same in the game, in its colliders and in Blender.
* **Water:** drain and fill the pool with the hoses, fresh or salt (salt makes it brackish, it never gets saltier). A **Pool Pump** or **Stream Machine** in the pump slot keeps it clear and makes the
  waterfalls run (`S_Waterfall`, `S_WaterfallTall`, `S_BrookStones`). Without one the pool turns green overnight.
* **15 animals of the shore** in 14 more colours (vampire and fiddler crabs, newt, fire-bellied toad, mudskipper, water dragon, basilisk, dwarf caiman, mourning gecko, emerald tree boa, three turtles, Count Crabula
  and the Loch Mess) and **five new fish and a shrimp** (red and blue) for the pool. They walk down the beach, swim, dive, float with their eyes out, climb back out, sit on rafts and lily pads; the basilisk runs across, the mudskipper goes on crutches, the tree boa hangs folded over its branch.
* **Two more from no book** (2026-12-25): the **Lifeguard Frog** (sunglasses, whistle, a lifebuoy on its back) and the **Handbag Caiman** (sun hat, pearls, a bag cut from a holiday shirt). Sometimes one is an extra guest in a
  customer's vivarium, if it gets along with everybody there (`World.Oddball`).
* **Company** (`Community`): nobody is ever eaten, but an animal that is afraid of a neighbour, can't stand its skin or wants to be alone hides, goes pale and won't sell. The tank card says who and why, and FishMart
  and the dex say which pool an animal needs.
* **A whole little world:** three kinds or more, somebody in the pool, somebody on land, no complaints, the right climate: +50 XP once per tank, a trophy, and buyers pay for it.
* **28 pieces** for the shore, from the waterfall to the duckweed; **nine finished vivariums** (`Scapes.All`, `viv` > 0), each with its tenants. Put the signature pieces of one together and it counts as complete.
* **Jobs** from level 3: catch everybody (legs into the carrier, fins into the bucket), drain the pool, brush the glass and the rocks, replace the pump, refill with the right hose, bring everybody home. From level 4 also
  set-ups from bare glass. Juno from Scales & Tails writes a letter that explains it, and two finished vivariums stand in the store.
* Made to measure at Glass Act: switch the designer to "Vivarium" and pick the shore. AquaMart has a tab for all of it.

## Checking it
`-tf_test viv` = the nine finished ones with everybody at home (`va_N` front, `vb_N` side, `vc_N` at the water line; `-tf_from -tf_to`), climate and company of each; `-tf_what shop` (from the box to a whole little
world, wrong water, a quarrel, food, net, night, save and load, phone, designer), `job` / `setup` (`-tf_loc N -tf_scape 16..24`), `store`. `-tf_test scape -tf_what job -tf_from 16` = where each one turns up and whether all its dirt can be reached.
`TF_MODE=viv Tools/lan.sh` = two players.

[tribe]: https://terrariumtribe.com/terrarium-vs-vivarium-explained/
[wiki]: https://en.wikipedia.org/wiki/Paludarium
[exo]: https://exo-terra.com/explore/academy/the-terrarium/paludariums/
[jbl]: https://www.jbl.de/en/areas/section/145/the-aquatic-terrarium-or-paludarium
[jf]: https://joshsfrogs.com/blog/what-is-a-paludarium-a-brief-introduction-to-two-habitats-in-one
[mix]: https://reptilesmagazine.com/?p=11656
[amph]: https://amphibiancare.com/2008/05/21/mixed-species-dilemma/
[vc]: https://www.petsmart.com/learning-center/fish-care/vampire-crabs-care-guide
[zoo]: https://www.zooplus.de/magazin/aquaristik/fischarten-portraits/krabben-im-aquarium
[aop]: https://aquariumofpacific.org/press/info/fish_that_shoot_water_to_be_featured_in_new_exhibit_at_the_aquarium/newsroom
[mud]: https://www.thatpetplace.com/articles/mudskipper-article
[splash]: https://seriouslyfish.com/species/copella-arnoldi
[newt]: https://caudata.org/cc/faq/FAQhou.shtml
[newt2]: https://www.petmd.com/exotic/fire-bellied-newt-care-sheet
[toad]: https://petmd.com/exotic/fire-bellied-toad-care-sheet
[bas]: https://burpee.org/zoology/green-basilisk/
[dragon]: https://www.petsmart.com/learning-center/reptile-care/a-set-up-guide-for-new-chinese-water-dragon-parents/A0034.html
[dart]: https://joshsfrogs.com/cms/keeping-mourning-geckos-and-dart-frogs-together

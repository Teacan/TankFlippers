# Terrarium models (Blender)

Every animal, plant, decoration, wall, floor and gadget for the terrariums is modelled in Blender 5.3 by the scripts in this folder,
driven through the **Blender MCP** (a headless Blender, no window). `terrarium.blend` is the result to look at or to edit by hand;
the game loads the exports in `Assets/TankFlippers/Resources/Terra` (`*.bytes` = mesh + skeleton or relief, `*.png` = skins, tiles, posters).

```bash
Tools/blender/start.sh &               # headless Blender with its MCP port (9896); BLENDER_EXE = another Blender
export BLENDER_MCP_EXE=blender-mcp     # the MCP server, if it is not on the PATH
EXTRA="p_decor p_gear" Tools/blender/go.sh beardie.png 3 "['front','side','top']" "(900,600)" c_lizards.bearded p_decor.baskrocks
python Tools/blender/mcp.py run Tools/blender/save.py     # sorts everything into rows and writes terrarium.blend
<Blender>/5.3/python/bin/python.exe Tools/blender/scrub.py  # removes the folders of your PC from it: always before a commit
```
`go.sh <picture> <per row> "<views>" "<(w,h)>" module.function …` builds the models, exports them and takes a picture (`Tools/out/blender/shots`). Look at it.

| File | What |
|---|---|
| `tflib.py` | the kit: smooth-blended volumes (OpenVDB) → mesh, noise, painting into a texture, armature + weights, bevelled boxes, tubes, leaves, export, picture |
| `lizards.py` | the lizard body: lofted torso, head, legs, toes, tail, eyes, mouth, scales |
| `c_leopard.py`, `c_lizards.py`, `c_more.py`, `c_crawl.py` | the animals: geckos, dragons, skink, iguana, salamander / chameleons, frogs, tortoises / snakes, tarantula, scorpion, mantis, snail, T. rex |
| `p_plants.py`, `p_decor.py`, `p_gear.py` | plants / caves, branches, rocks, ornaments / lamps, UV bars, rain, lid, doors, carrier, spray bottle, food, droppings |
| `p_play.py`, `p_clinic.py`, `p_rooms.py` | glove, broom, dustpan, water bowls, the Travel Tank / the dentist's practice / the furniture of the job houses' back rooms |
| `q_decor.py` | the shop's room decoration (`Q…`): globe, arcade, mirror ball, singing bass, whale, lamps, plants, … What turns by hand is a file of its own (`_Body`, `_Part`; `RoomView`) |
| `h_halls.py`, `h_halls2.py` | what stands in the middle of the big halls (`H…`): fountain, piano, lab bench, fry tubs, forklift, submarine, octopus slide, information desk, dig site, … Where: `Game/Places/Halls.cs` |
| `z_zoo.py`, `z_cart.py` | the zoo's newer animals (`Z…`: rhino, tiger, bear, kangaroos, goat, sheep, llama, red panda, capybara, ostrich, peacock, duck, sea lion; skeleton and poses: `Art/Animals/ZooArtBlend.cs`) / the golf cart, its coats, roofs with ears, tails (`Art/Places/CartArt.cs`) |
| `p_meadow.py` | grass, high grass, flowers, ferns, bushes, stumps (drawn by `Gameplay/Views/Meadow.cs`) |
| `local.sh` | builds single models in a Blender of its own, exports them and renders one picture: `EXTRA="p_decor p_gear p_rooms" Tools/blender/local.sh out.png 4 "((30,20),)" "(1400,700)" p_rooms.pod` |
| `p_tiles.py`, `p_posters.py` | repeating reliefs for walls (0.5 m) and floors (0.36 m) / the three posters |

**Conventions.** Blender +Y = forward, +Z = up; the exporter turns it into Unity's (x, z, y). Animals are 1 unit long (nose to tail), the game scales them
to `FishSpecies.length`; bones: `root, chest, neck, head, jaw, tail1…n`, legs `fl1 fl2 fl3` (front left upper, lower, foot) and so on. Props are in metres,
standing on z = 0. Vertex colours are linear, vertex alpha 0 = glows. A long body that
bends (the snakes) sets `Body.rings`: the decimated belly has no points along the body otherwise and turns into a polygon when it coils. A new coat of an existing animal is one more entry in its `skins`.

**After every export of a prop:** `python Tools/blender/check_out.py`. Blender draws both sides of a face, the game only the front: a cup that is wound the wrong way looks fine in the picture here and shows its far inner wall there. A face made by hand (`bm.faces.new`) with hollow corners needs `bm.normal_update()` before `from_bm`,
or its triangles lie on top of each other and flicker (`-tf_test zfight` finds that).

**New animal:** a function here → `go.sh` → a line at the END of the last list in `CritterDB` (now `Goofy()`, which also holds two fish). **New prop:** a function here → a `PM` at the end of the enum → `PropArt.IsBlend` → an
`Add(…).Ld()` at the end of `ItemDB.Terra`. **New wall or floor:** a tile → a row at the end of `BackArt` / `FloorArt` + its `PM`, then `TerraSets`.

## The aquascapes (`s_*.py`, `scapes.blend`)

75 stones, roots, mosses and plants that fit together into 16 pictures ([`docs/AQUASCAPES.md`](../../docs/AQUASCAPES.md)). They are made to look real, so they have a kit of their own:
the mesh only says *which material* a triangle wears, the game's `TF_Natural` shader does the rest.

```bash
Tools/blender/py.sh 'result={"r": str(s_scapes.stream())}'                                       # rebuild a piece and export it (Assets/TankFlippers/Resources/Scape/S_*.bytes)
Tools/blender/py.sh 's_kit.view(["S_Stream","S_FernBank"], "a.png", res=(1500,700)); result={}'     # a picture of some pieces (Tools/out/blender/shots). Look at it.
Tools/blender/py.sh 's_tex.solids(["cork"], "cork.png"); result={}'                             # repaint a stone / wood / soil texture (N_*.png), with a contact sheet
Tools/blender/py.sh 's_kit.save(); result={}'                                                   # writes scapes.blend (only with all 75 pieces in the running Blender: append them first)
<Blender>/5.3/python/bin/python.exe Tools/blender/scrub.py scapes.blend                          # always before a commit
```

| File | What |
|---|---|
| `s_kit.py` | `Piece`: `rock` (a ball cut by planes, slate layers), `wood` (`Limbs`), `mossbase` / `moss` (cards that follow a mask), `drape` (hanging strands), leaves, export, `view`, `save` |
| `s_tex.py` | the repeating textures: river stone, shards, boulder, slate, cork, bark, driftwood, soil, sand, gravel, moss mat (colour, height, roughness) |
| `s_leaf.py` | the sheet of 32 leaves and moss shoots, drawn branch by branch |
| `s_plants.py`, `s_scapes.py` | the plants and mosses / the hardscape pieces, sorted by picture |

## The vivariums (`v_*.py`, `s_vivarium.py`, `s_banks.py`, `vivarium.blend`)

Animals of the shore, pool fish and 28 pieces for land and water ([`docs/VIVARIUMS.md`](../../docs/VIVARIUMS.md)). The animals use the terrarium's kit (`tflib.py`: loft, rig, painted skin), the pieces the aquascapes' one.

| File | What |
|---|---|
| `v_crabs.py`, `v_shore.py`, `v_fish.py` | vampire and fiddler crabs, Count Crabula / newt, toad, mudskipper, water dragon, basilisk, caiman, gecko, boa, turtles, the Loch Mess / five small fish and a shrimp; each file ends with `ALL` (call them to rebuild and export) |
| `v_stage.py` | a little set with light and ground for portraits |
| `s_vivarium.py` | waterfalls, mangroves, basking logs, bank and floating plants (the path of the water down a fall is copied into `Art/Tanks/FallView.cs`) |
| `s_banks.py` | the game's own bank (`VivShape`) in Python: `picture(file, size, kind, brack, parts, …)` renders a whole vivarium. Lay one out here, then copy the numbers into `Game/Scapes.cs` |

`p_gear.py` has the pool pump and the stream machine. Saved to `vivarium.blend`; scrub it like the others.

## The vet's case and the goofy six (`p_vet.py`, `vet.blend`; `g_goofy.py`, `goofy.blend`)

`p_vet.py` = the case ([`docs/VET.md`](../../docs/VET.md)): `case` (shut, for the hand and the icon), `casebody` and `caselid` (the game swings the lid), and the six remedies. Where each stands is written in
`VetCaseView.Spots` too: change both. `show("a.png", missing=(2,))` renders it open, without remedy 2.

`g_goofy.py` = Snorkel Bass, Taxi Boxfish, Caravan Tortoise, Viking Dragon, Lifeguard Frog, Handbag Caiman. `dress(module, function, name)` builds an animal of another script and hands over the model
before it is exported: the way to put an existing animal in a costume. `repaint` colours over its coat, `words` sets block letters from boxes (sharp on a small skin).

## Everybody who isn't a player (`n_kit.py`, `n_cast.py`, `n_shops.py`, `n_people.py`, `people.blend`)

`n_kit.py` = the kit: `Folk(name, palette)` with `frame` (heights of the joints), `trunk`, `arm`, `leg`, `cloth` (skirts and coats: a spring bone, below the hip they go along with the legs), `head`, `nose`, `on_head`, `patch`, `button`,
`glasses`. Paint is a slot (`SLOTS`), not a colour: the game chooses the colours of the passers-by. Everything is made of soft volumes, few and big (the game inks every small bump black).
`n_cast.py` (looks 1–19) and `n_shops.py` (20–27) = one function per person, `n_people.py` = bodies `b_…`, heads `f_…`, hair `h_…`, hats `c_…`, beards `w_…`, glasses `g_…`. The eyes and the mouth of a picture are stand-ins, the
game makes living ones at `@eye` and `@mouth`.

```bash
EXTRA="n_kit n_cast n_shops n_people" Tools/blender/local.sh "$PWD/Tools/out/a.png" 4 "((22,8),)" "(1600,900)" n_cast.edna n_people.b_tee   # build, export, picture
"$BLENDER_EXE" --background --python Tools/blender/n_save.py     # everybody into people.blend (exports nothing), then scrub.py people.blend
```

## Measures

A piece is in metres, seen from the front (x to the right, y away from you), standing on z = 0 with its foot about 2 cm deep in the floor. Keep it under ~25 k triangles: moss cards add up.

## The cars and the shop's sign (`t_cars.py`, `cars.blend`)

`hatch`, `sedan`, `pickup`, `van` = the bodies without wheels (`TCar…`), `wheel` and `wheel2` (radius 1, the game scales them), what goes on a roof or into the bed (`TRoof…`, `TBedLoad`), and the sign, its nail and the neon at the
shop's door. **Paint:** `KEY` (magenta) and `KEY2` (cyan) are swapped for the car's colours in the game (`Art/Places/CarArt.cs`, which has the axles, track and wheel size again: change both). Build **one or two bodies per Blender**: all four
in one run crash it. `t_save.py` writes `cars.blend` (scrub it like the others). `look0` … `look3` = pictures with wheels and paint (they export `ZLook…`, delete those).

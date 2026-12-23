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
| `p_tiles.py`, `p_posters.py` | repeating reliefs for walls (0.5 m) and floors (0.36 m) / the three posters |

**Conventions.** Blender +Y = forward, +Z = up; the exporter turns it into Unity's (x, z, y). Animals are 1 unit long (nose to tail), the game scales them
to `FishSpecies.length`; bones: `root, chest, neck, head, jaw, tail1…n`, legs `fl1 fl2 fl3` (front left upper, lower, foot) and so on. Props are in metres,
standing on z = 0. Vertex colours are linear, vertex alpha 0 = glows. A long body that
bends (the snakes) sets `Body.rings`: the decimated belly has no points along the body otherwise and turns into a polygon when it coils. A new coat of an existing animal is one more entry in its `skins`.

**New animal:** a function here → `go.sh` → a line at the END of `CritterDB.AddAll`. **New prop:** a function here → a `PM` at the end of the enum → `PropArt.IsBlend` → an
`Add(…).Ld()` at the end of `ItemDB.Terra`. **New wall or floor:** a tile → a row at the end of `BackArt` / `FloorArt` + its `PM`, then `TerraSets`.

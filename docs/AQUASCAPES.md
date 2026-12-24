# Aquascapes

Sixteen finished tanks and the 75 pieces they are made of (2026-12-24). The owner's mood board shows real aquascapes and moss terrariums; every picture was taken
apart into pieces that **fit back together into the whole picture, and also work on their own** in any tank. (The photos on the board belong to other people: they are
references only and are not in this repo.)

Models: [`Tools/blender`](../Tools/blender/README.md) (`s_*.py`, `scapes.blend`). Code: `Data/ScapeItems.cs` (the pieces as things to buy), `Game/Scapes.cs` (the finished
pictures, what belongs together, jobs), `Game/World/WorldScapes.cs` (placing them, the reward), `Art/Props/NatArt.cs` + `Resources/Shaders/TF_Natural.*` (the natural look), `Tests/TestScape.cs`.

![All sixteen](img/aquascapes.jpg)

## The pictures

| # | Scape | What it is built from (**bold** = the pieces that make the picture) | Tank |
|---|---|---|---|
| 0 | Zen Garden | **Reaching Branch, Garden Stones, Standing Stones, Bent Stump**, Moss Islands, Loose Stones, Feather Stems on raked sand | 1.2 m |
| 1 | Bonsai Arch | **Root Arch, Rooted Hill left + right, Old + Young Moss Bonsai**, Pearlweed Lawn, Hairgrass | 1.2 m |
| 2 | The Wave | **Mossy Crest, Curl, Fan, Foam**, lawn and grass in front | 1.2 m |
| 3 | The Bare Wave | **Breaking Crest, The Curl, Wind Fan, Foam Line**: the same wave before anything grew on it | 1.2 m |
| 4 | Weeping Cliffs | **Weeping Cliff, Twin Peaks, Mossy Slab**, Feather Stems, Frogbit | 0.6 m, round |
| 5 | Nature Corner | **Corner Root, Water Wisteria, Frogbit** with its hanging roots, Red Rotala, ferns, lawn | 0.9 m |
| 6 | Night Jungle | **Jungle Root, Tall Vallisneria, Water Wisteria, Lily Stems**, ferns, grass, stones | 1.2 m |
| 7 | Sunroom | **Windowsill Shelf** (its plants stand above the water), **Marsh Tangle**, lawn, Anubias | 0.9 m, open |
| 8 | Red Root Cube | **Red Root Knot, Leafy Bush, Cracked Boulders** | 0.6 m |
| 9 | Root Hill | **Root Hill, Top + Slope**, Vallisneria, white sand | 1.2 m |
| 10 | Floating Isles | **Floating Isle, Twin Isles, Island Steps, Sky Bonsai** (its crown grows out of the tank) | 1.2 m, open |
| 11 | Moss Canyon | **Canyon Side left + right, Slate Bridge, Slate Pool** | terrarium 0.7 m |
| 12 | Fallen Giant | **Peat Bank, Fallen Trunk**, mosses, fern | terrarium 0.6 m |
| 13 | Cork Ledges | **Cork Cliff, Cork Terraces, Cork Boulders, Pale Root**, mosses | terrarium 0.9 m |
| 14 | Misty Corner | **Mossy Climber, Fern Bank, Living Wall** | terrarium 0.6 m |
| 15 | Mossy Riverbank | **Mossy Bow, Fern Bank, Golden Brook, Living Wall** | terrarium 1.2 m |

Twelve kinds of moss (Riccardia, Java, Pellia, Spiky, Weeping, Riccia, Flame, Fissidens, Christmas, Star, Peacock, Mini Christmas) come from the board's moss chart, each as a cushion
on a stone or a twig. New floors: Aqua Sand, Garden Sand, Aqua Soil, Brook Bed, Black Earth. New backdrops: Light Screen (lights up with the tank's lamp), Teal Film, Black Film (terrariums).

## In the game

* **Building one.** The pieces are in Reef & Ripple (own AQUASCAPING shelf), Scales & Tails (terrarium pieces) and AquaMart. The description and the hint at the bottom say which picture a piece
  belongs to. Hold it near a partner that already stands in the tank and it **snaps into its place** ("Fits like it grew there"); turn it more than 50° away and it stays free. All signature
  pieces in place = the picture is complete: +40 XP, a trophy (Nature Scaper), and buyers pay more for the tank (+14 looks).
* **Jobs.** About half of the cleaning jobs whose first tank has the right size bring a finished scape: its own tank, floor, backdrop and lamp, every piece where it belongs, all of it overgrown.
  20 % more pay, its own title and story. The client wants nothing rearranged and the floor stays in.
* **Dirt only where a brush gets.** In a tank this full the pieces hide each other. `Scapes.Seen` works out once per picture which spots can be seen from where a player stands, and only those get dirty
  (`DirtSurface.Only`); before that a third of the dirt could not be reached. Every peer computes the same mask.
* **Leaves end at the glass.** Stone and wood must stand inside (`Scapes.Keep`), leaves may be longer than the tank: the shader cuts them at the panes (`DirtSurface.Glass`).
* **Shops.** Two scapes are on show in Reef & Ripple, three in Scales & Tails.

## How the look works

Everything else in the game is toon shaded with ink lines. The scapes are meant to look as real as possible, so they have their own shader, `TF_Natural`, on the same light and the same dirt:

* **Solids** (stone, slate, cork, bark, driftwood, soil, sand, gravel, moss mat …) are repeating textures with height, colour and roughness, drawn in Blender's Python (`s_tex.py`) and laid on from three sides, or along
  the wood. `NatArt.Init` turns the heights into normal maps on the graphics card once (behind the title screen).
* **Leaves and mosses** are cards cut from one sheet (`s_leaf.py`: 32 kinds, each drawn from its botany: java moss forks irregularly, Christmas moss in triangles, Fissidens like feathers). They take the normal of the clump they
  grow on, so a bush is lit like a bush and not like a pile of paper; light shines through; the tips move in the water.
* **Which material** a triangle wears is in its texture coordinates (slice number × 64 + position): one mesh, one material, one draw call per piece.
* No ink line on them (`TF_Outline` skips what the natural shader marks). 50–120 k triangles per scape; eight of them in one room cost 3 ms per picture on an RX 6950 XT (`-tf_test perf`).

## Adding to it

* **A new piece:** a function in `s_scapes.py` / `s_plants.py` (`Piece("S_Name", seed)`, then `rock`, `wood`, `moss`, `drape`, leaves, `done()`), a `PM` at the END of the enum, a row at the END of
  `ScapeItems.All`. Saves count items by position.
* **A new picture:** a `ScapeDef` at the end of `Scapes.All`: tank, floor, backdrop, `parts` (x to the right, y away from you, seen from the front), `set` = its signature pieces, title and blurb for the job.
* **Check it:** `-tf_test scape -tf_what fit` lists every stone or branch that sticks out of the glass, in centimetres. Then look at the pictures.

| Test | What |
|---|---|
| `Tools/run.sh -tf_test scape` | all 16, a picture from the front and one from the side (`sc_NN`, `sd_NN`; `-tf_from` / `-tf_to`), build time, triangles |
| `… -tf_what fit` | no pictures: what sticks out of the glass |
| `… -tf_what items` | every piece on its own |
| `… -tf_what build -tf_scape N` | builds picture N by hand: buy, snap, complete, reward, corner, save and load |
| `TF_MODE=scape Tools/lan.sh` | two players at such a job: same pieces, same dirt (`fresh sums`, `late sums` identical) |
| `… -tf_what store` | the shelf, the show tanks and both galleries; is everything for sale; buys two pieces |
| `… -tf_what job -tf_from A -tf_to B` | takes a job with each scape: travel, pieces, free floor, can every bit of dirt be reached, before / clean pictures |

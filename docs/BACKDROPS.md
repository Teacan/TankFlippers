# Tank backdrops and floors

What real aquariums use behind and under the water, and what the game made of it (2026-12-23).
Code: `Art/Tanks/BackArt.cs` (catalogue, tank glue), `Art/Tanks/BackWalls.cs` (one builder per wall), `Art/Tanks/BackPaint.cs` (posters),
`Art/Tanks/FloorArt.cs` (floors), `Art/Tanks/Flora.cs` (moss, leaves, rocks, branches, corals), `Game/Places/TankLooks.cs` (who has what).

## What the research found

**At home**
* Painted or foiled glass and printed posters are the cheapest backs; next come moulded 3D panels of polyurethane or polystyrene with
  an epoxy skin, a few centimetres deep: stone, clay, roots and bark ([Aqua-Fish guide][1], [Juwel STR 600][2], [Juwel Stone Clay][3]),
  Amazon root banks, red gneiss, basalt, granite, white limestone ([Back to Nature Amazonas][4], [Basalt / Gneiss][5]).
* Real materials: stacked slate, lava rock, driftwood ([hardscape overview][6]), pressed tree fern panels ([Highland Moss][7]).
* Living walls: moss pressed between two meshes until it grows through ([moss wall guide][8]) and plants tied to a green mat
  ([Aquarium Co-Op][9]).
* Moving ones: waterfalls over stacked rock or wood in paludariums ([Practical Fishkeeping][10], [Josh's Frogs][11]) and
  underwater "sand falls": an air lift carries fine sand up and lets it run over a ledge ([sand fall guide][12]).

**In zoos and public aquariums**
* Rockwork is sculpted from sprayed concrete or fibreglass, then painted and aged ([Cost of Wisconsin][13]). The Giant Ocean Tank in Boston
  is a fibreglass rock shell covered with thousands of hand-made corals ([New England Aquarium][14]).
* Flooded Amazon forests with man-made giant trunks and vines ([New England Aquarium][15], [National Aquarium][16]).
* Kelp forests that sway in a surge ([Two Oceans Aquarium][17]), shipwrecks ([Oceanarium Bournemouth][18]), sunken cities
  ([Atlantis by Sea Life][19]), mangrove roots ([New England Aquarium][20]), eelgrass on sand ([Orange Coast College][21]).

**Floors**
* Gravel from 1–2 mm up to pea size, sands, dark plant soil, crushed coral, slate and lava ([substrates][22]); carpets of low plants,
  slopes from a shallow front to a deep back ([aquascaping][23]).
* Leaf litter, twigs and seed pods over sand as in the Rio Negro ([Amazonas Magazine][24]); boulders on sand as in
  Lake Malawi ([biotope][25]); glass marbles in breeding tanks.

[1]: https://en.aqua-fish.net/articles/aquarium-backgrounds-guide
[2]: https://www.juwel-aquarium.de/de/zubehoer/decoration/backgrounds/str
[3]: https://juwel-aquarium.de/en/equipment/decoration/backgrounds/stone-clay
[4]: https://www.aquasabi.com/Back-to-Nature-Background-Slimline-Amazonas
[5]: https://aquasabi.com/Back-to-Nature-Background-Slimline-Basalt-Gneiss
[6]: https://www.practicalfishkeeping.co.uk/features/get-to-grips-with-hardscape/
[7]: https://highlandmoss.com/tree-fern-xaxim-panels/
[8]: https://gensou.sg/aquarium-moss-wall-guide/
[9]: https://aquariumcoop.com/blogs/aquarium/diy-plant-background-wall
[10]: https://www.practicalfishkeeping.co.uk/features/how-to-set-up-a-paludarium/
[11]: https://joshsfrogs.com/blog/make-vivarium-waterfall
[12]: https://www.gcshop-sg.com/blogs/plants-aquascaping/how-to-build-an-underwater-sand-waterfall-airlift-system-guide
[13]: https://www.costofwisconsin.com/aquarium-exhibit-fabrication/
[14]: https://www.neaq.org/giant-ocean-tank
[15]: https://www.neaq.org/amazon-rainforest
[16]: https://aqua.org/stories/2023-01-26-swimming-among-the-tree-trunks
[17]: https://www.aquarium.co.za/exhibits/kelp-forest-exhibit
[18]: https://www.oceanarium.co.uk/news/unveiling-our-new-ps200k-underwater-shipwreck-display
[19]: https://www.legoland.de/en/Explore/Activities/LEGO-X-TREME/LEGOLAND-ATLANTIS-BY-SEA-LIFE/
[20]: https://www.neaq.org/all-about-mangroves/
[21]: https://orangecoastcollege.edu/academics/math-sciences/marine-science/aquarium/eelgrass-exhibit.html
[22]: https://en.wikipedia.org/wiki/Substrate_(aquarium)
[23]: https://en.wikipedia.org/wiki/Aquascaping
[24]: https://www.amazonasmagazine.com/2017/06/06/building-a-biotope-a-step-by-step-rio-negro-aquarium/
[25]: https://aqua-fish.net/biotopes/lake-malawi

## What is in the game

| Material | Backdrops | Floors |
| --- | --- | --- |
| Posters | Ocean Blue, Midnight, Jungle, Deep Space | |
| Stone | Rock Wall, Slate Stack, Basalt Cliff, Red Canyon, Lava Vent, Ice Cave | River Gravel, Black / Neon / Glacier Gravel, River Cobbles, Slate Chips, Lava Grit |
| Sand | Sand Falls (really falling) | Fine Sand, White Sand, Red Canyon Sand, Raked Zen Sand, Shell Bed, Crushed Coral |
| Wood and roots | Root Wall, Branch Tangle, Flooded Forest, Bamboo Grove, Mangrove Roots | Bark and Twigs, Leaf Litter, Ship Deck |
| Green | Moss Wall, Plant Wall, Grass Bank, Kelp Forest | Moss, Grass and Clover Carpet, Seagrass Meadow, Plant Soil |
| Water | Waterfall Cliff (climbs over the rim, real running water) | |
| Built | Sunken Temple, Shipwreck Hull, Coral Reef | Temple Tiles, Pirate Gold, Glass Marbles |

* **Where:** AquaMart > Setup > Floors / Backdrops, the gallery and the floor shelf in Reef & Ripple, the tank designer at Glass Act.
* **Backdrop:** hold the panel, aim at a tank, [E]. It slides in, the old one is in your hands. Fish and water may stay in.
* **Floor:** as before: drain, scoop the old one out, pour, roll or lay the new one in.
* **Dirt:** a sculpted wall grows its own algae. Brush, pressure washer (dry tank) or a shrunk diver clean it; the last 10 % go by themselves.

## Adding one

* **Backdrop:** a row at the END of `BackArt.All`, a constant, a builder in `BackWalls.cs` and its `case` in `Sculpt`, a `PM.Back…` value at the end of the
  enum and in `PropArt`'s `case` list. `w.Relief(...)` sculpts the surface, `w.On(u, y)` is a point on it, `w.q` the scale (0.5 nano … 3 great hall): multiply every
  size by it. Everything see-through or moving goes into `w.leaf` / `w.falls`. The packed format of custom tanks holds 25 backdrops (`ItemDB.PackSpec`): one more needs a new format.
* **Floor:** a row at the END of `FloorArt.All`, a `case` in `Dress`, a `PM.Floor…` value. Pebbles come from the row itself (`coarse`, `pr`, `density`).
* **Check it:** `-tf_test backs [-tf_what floors|items|sizes]`, `-tf_test putup`, `-tf_test tour -tf_clean 1`, `TF_MODE=back Tools/lan.sh`.

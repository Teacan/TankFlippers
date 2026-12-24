# The radio's songs

Ten songs and four station jingles, composed for Tank Flippers and produced in **FL Studio 2026**. The game plays them from
`Assets/TankFlippers/Resources/Music/*.ogg` (see `Core/Radio.cs`).

| File | Song | On air as | Style | BPM |
|---|---|---|---|---|
| `scrub_the_funk` | Scrub the Funk (title screen) | The Sponge Brothers | Funk | 104 |
| `lazy_goldfish` | Lazy Goldfish | Nap Bowl | Lo-Fi | 78 |
| `algae_bossa` | Algae Bossa | Barnacle Bossa Trio | Bossa Nova | 134 |
| `surf_n_scrub` | Surf 'n' Scrub (plays when the police are coming) | Finn & The Flippers | Surf Rock | 168 |
| `bubble_disco` | Bubble Disco | Blub Machine | Disco | 120 |
| `night_shift_shrimp` | Night Shift Shrimp (night jobs) | Shrimp Louis Quartet | Sneaky Jazz | 118 |
| `captain_flippers_polka` | Captain Flipper's Polka | Capt. Flipper & his Accordion | Polka | 132 |
| `moonjelly_waltz` | Moonjelly Waltz | The Drift-Offs | Waltz | 92 |
| `coral_skank` | Coral Skank | Reef Turtle Sound System | Dub Reggae | 76 |
| `pressure_washer` | Pressure Washer | NEON GUPPY '86 | Synthwave | 126 |
| `jingles` | four station jingles, 8 s apart | DJ Clam | | 120 |

* `projects/*.flp`: the FL Studio projects. Open them, change what you like (they only use instruments and drum kits that come
  with FL Studio: FLEX with its General MIDI library, FPC kits, Fruity Limiter / Delay / Reverb), save, then
  `python Tools/music/make.py --edited surf_n_scrub` renders the song and puts it into the game.
* `score/*.py`: the notes as text (`songs1.py` … `songs3.py`, `jingle.py`) and the kit that turns them into projects.
  `python Tools/music/make.py surf_n_scrub` writes the project from the score, renders it with FL Studio's own command line
  renderer and exports it. **This overwrites the project**, so use `--edited` after changing one by hand.
* Every song ends up at −16 LUFS with peaks below −1 dB, so none is louder than the next.

**A new song:** save `projects/my_song.flp`, add `my_song=None` to `NAMES` in `make.py`, run it with `--edited my_song`, then
add a line at the end of the real songs in `Core/RadioDB.cs` (title, artist, BPM, colours; `Real` counts them), put its number
on the stations and paint a sleeve in `UI/Kit/CoverArt.cs`.

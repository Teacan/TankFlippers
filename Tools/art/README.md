# The pictures on the walls

65 paintings, posters, photographs, signs and rugs, all made here: nothing is downloaded. They share **one sheet**
(`Assets/TankFlippers/Resources/Art/Pictures.jpg`, 4096 × 4096, and `pictures.txt` with the place of each on it), so every picture and
every frame in the game is one material.

```bash
Tools/seq.sh models                      # 1. the game writes its own models (fish, people, animals) to Tools/out/t_models/models
Tools/art/sit.sh mona pearl              # 2. Blender dresses them up, lights and renders them: Tools/out/art/cut/<name>.png (needs step 1)
python Tools/art/make.py mona pearl      # 3. they get painted (or printed, or woven): Tools/out/art/pics/<name>.png. No name = all of them
python Tools/art/make.py --pack          # 4. all of them onto the sheet
```

| File | What |
|---|---|
| `stage.py`, `sitters.py` | Blender: the stage (light, camera, wigs, hats, coats) / who sits for which picture |
| `paint.py` | the painter: brush strokes that follow the shapes, canvas, varnish, cracks; skies, seas, old paper, print |
| `gallery.py` | the oils: Mona and the Koi, The Night Watch, Starry Bay, … |
| `posters.py` | travel, concert and film posters, charts, photographs, signs, needlework, a child's drawing |
| `rugs.py` | drawn flat, then woven thread by thread |
| `make.py` | runs them six at a time at low priority, packs the sheet |

**A new picture:** a function in `gallery.py` / `posters.py` / `rugs.py`, a line in the `ALL` table at that file's end, then `make.py name` and `make.py --pack`. In the game:
`PictureArt.Picture("name", height, Frame.Gilt)` (frames: Gilt, Wood, Black, White, Poster, Tape, Enamel, Bare). To sell it: a `PM` at the end of the
enum and a line at the end of `RoomItems` (`Scripts/Runtime/Data/RoomItems.cs`). To hang it in a job's room: `Game/Places/Dress.cs`.

**The sheet stays square and a power of two.** With any other size Unity can't compress it together with its mipmaps (96 MB instead of 21).
The packer finds the largest scale that still fits by itself.

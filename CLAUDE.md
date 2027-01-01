# CLAUDE.md: working guide for Tank Flippers

Read this first, then [`GAMESTATE.md`](GAMESTATE.md) (status, next steps, known issues) and
[`README.md`](README.md) (game overview, controls).

## How the owner wants you to work
* **Work autonomously.** Don't ask questions or bother the owner. Make sensible decisions yourself.
* **Fix bugs yourself.** If stuck, take the fastest fix. Don't spend long on one problem; try another route.
* **Make it as good as you possibly can.** Quality, juice and polish matter (satisfying cleaning, funny moments).
* **Send visual updates** (screenshots) after each big step.
* **After every big step:** update `GAMESTATE.md` (move items between sections and date it), commit, and
  **push to GitHub** (`origin main`).
* Target: Windows PC, default **1920×1080**, plus 2K (2560×1440) and 4K options. The UI must look right at all of them.
* **New Input System only** (`UnityEngine.InputSystem`). Never use `UnityEngine.Input`.
* Scripts compile in seconds: never use long fixed waits. Check the log or console for errors after every change.
* **Mind the PC (owner, 2026-12-23: seven test windows at once nearly crashed it).** Do as much as you can without opening
  anything, look what the owner has open and how busy the PC is before a build or a test, test last and **one test at a
  time** (`Tools/seq.sh` does all of that). The test scripts open no window and run at the lowest priority: keep it that way.
* **Hands off the mouse (owner, 2026-12-26: tests kept throwing them out of the game they were playing).** Even without a window Unity comes to the front when it starts and lets go of the mouse lock when it quits (measured).
  So the scripts run the game and the editor in a window station of their own (`Tools/quiet.cs`, `"${QUIET[@]}"` in `env.sh`): **never start `TankFlippers.exe -batchmode` or a batch build without it.** Nothing in the game may touch `Cursor.*` or warp the
  mouse in batch mode. `playing` (`playing.ps1`) sees whether somebody plays: `seq.sh` waits then, `lan.sh` skips. No build and no test while a game is in front.
* When finishing a session in the editor: stop Play, save the scene, and end with a short summary plus the controls.

## Environment
* Unity **6000.7.0f1**. On the original machine: `E:/Unity_Projekte/hub/6000.7.0f1/Editor/Unity.exe`
  (set `UNITY_EXE` elsewhere, e.g. a Unity Hub install: `export UNITY_EXE="/c/Program Files/Unity/Hub/Editor/6000.7.0f1/Editor/Unity.exe"`).
  Project: this repo root. If the editor has the project open, batch builds fail: use a second clone for the batch loop.
* Packages: URP 17.7, Input System 6.7, uGUI + TMP 2.7, Netcode for GameObjects 2.14, Unity Transport.
* Shell: the `Tools/*.sh` scripts are for **Git Bash** on Windows. Blender is at
  `E:/SteamLibrary/steamapps/common/Blender/blender.exe`: the terrarium animals, plants, decor, walls, floors and the aquascapes are modelled in it, headless, through the
  Blender MCP (scripts, how-to and the `.blend` in [`Tools/blender`](Tools/blender/README.md)). Everything else is procedural.

## Build and test loop (the fast path)
```bash
Tools/build.sh                         # batch-compile + build Build/TankFlippers.exe (~5–15 s warm)
Tools/build.sh TF.TFSetup.SetupProject # recreate layers / renderer / net prefabs / Main scene
Tools/seq.sh "ui" "hud" "hud@4k:300:-tf_shotname h4k:3840x2160"   # several tests, strictly one after the other, each waits until the PC has room
                                       # (mode[@tag][:timeout[:arguments]][:WxH]; results Tools/out/t_<mode><tag>/, summary Tools/out/seq.txt)
Tools/run.sh -tf_test hud              # the whole overlay at work: messages, popup, chat, travel wave, checklist, hold ring, tank card, designer (hud_*): HUD OK
Tools/run.sh -tf_test play             # solo play-through, writes screenshots p01..p19
Tools/run.sh -tf_test shop             # shop systems: repair, unbox, buy, plant, bag, sell, steal (s01..s05)
Tools/run.sh -tf_test saveload         # save → title → load: prints SAVELOAD OK / DIFF
Tools/run.sh -tf_test oldsaves         # copies of this PC's real saves (slots 0-2) load, save in the new format and load again (os_*; -tf_file PATH = that save instead): OLDSAVES OK / FAIL
Tools/lan4.sh                          # host + 3 clients: gags, late join, leave/rejoin; prints MATCH per client
Tools/run.sh -tf_test progression      # debt → finale → refusal → ending: prints PROGRESSION OK / FAIL
Tools/run.sh -tf_test pond -tf_loc 12  # pond job: block, climb in, scrape, climb out, payout (12 or 13); POND GEAR (pond-only filters / pumps) + POND STEPS CLEAN
Tools/run.sh -tf_test bugs2            # wall push, throw through wall, NPC path, two-tank job
Tools/run.sh -tf_test cleanfeel        # prop reachability, fish mesh NaNs, sponge grime, sticky scrub, scrub hold
Tools/run.sh -tf_test fishlife         # air pump timer, stranded fish flopping and dying, wading squashes fish
Tools/run.sh -tf_test lighting         # tank LED on/off (caustic spot light), shop light switch (l01..l06)
Tools/run.sh -tf_test perks            # perk buy + level gate, Haggler price, plant effects, gravel swap shop + job (k01..k07)
Tools/run.sh -tf_test workshop         # gift, cleaning table unfold/clamp/scrub/fold, Decor Studio glue, shelf sale, save (w00..w11)
Tools/run.sh -tf_test fishbay          # FishBay app: buy every listing, check conditions / scams / deliveries (b01..b04)
Tools/run.sh -tf_test setup            # setup job: bare tank → gravel, gear, decor, water, fish, payout (n01..n06; -tf_loc N)
Tools/run.sh -tf_test night            # night jobs: lock, lake poach + getaway, busted, heist + owner, raid, cool-off (q00..q14); LOOT BUCKET + LOOT HOME
Tools/run.sh -tf_test angling          # the lake: size, islands, spots, four boats; three casts with the rod, a fish that gets away, range check, the beam (g01..g12): ANGLING OK / FAIL
TF_MODE=lake TF_TIMEOUT=170 Tools/lan.sh  # two players: the guest watches the host fish (rod, line, leaping fish), then both stow a bucket at the villa: LAKELAN HOST OK, LAKELAN JOIN OK
Tools/run.sh -tf_test rack             # heist: three buckets on the van's loot shelf, one down again, all fish come home (h01..h03): RACK OK / FAIL
Tools/run.sh -tf_test feedback         # sponge from inside, crust in corners, light bars, eye heights, price cards, revving (f01..f07): FEEDBACK OK / FAIL
Tools/run.sh -tf_test print            # a fingerprint of everything made in code (models, tools, bodies, fish, tanks, icons, sounds) in print.txt; -tf_what places = every location. Compare the file before and
                                       # after a clean-up: same lines = nothing changed (people, animals, cars and what they stand next to differ from run to run): PRINT OK
Tools/run.sh -tf_test loadtime         # title warm-up, start of a game, 8 trips: ms frozen, meshes and MB after each ("[TF] Load" lines = where the time went)
Tools/run.sh -tf_test tour             # visit every day job + venue (-tf_from 1 -tf_to 18, night worlds skipped), 2 shots each; -tf_ext 1 = street/corner/across/van shots
Tools/run.sh -tf_test houses           # every back room of the day jobs 1-13 from its door and back, residents roam, never in furniture (hs..): HOUSES OK / FAIL. In parts: -tf_loc 5,7,8 ; -tf_pics 1 = without the
                                       # waiting for the residents ; -tf_loc 0 = the stores' staff rooms, 17 = the keepers' rooms in the zoo (hc..)
Tools/run.sh -tf_test heist            # villa break-in: locked doors, doorbell lure, pick the garden door, kick the front door (hz01..): HEIST OK / FAIL
Tools/run.sh -tf_test decorate         # pebble bed (front, top, sand swap), decorate view: zoom, panes fade, turn, place (dc01..dc07): DECORATE OK / FAIL
Tools/run.sh -tf_test venues           # Castellane Manor, Wildwood Zoo: tanks, gallery, visitors (ve01..): VENUES OK / FAIL
Tools/run.sh -tf_test zoo              # Wildwood Zoo: portraits, every pen, animals stay in, players stay out, free paths (animals_N, pens_N, zo01..): ZOO OK / FAIL; -tf_what pics (pens and grounds only) | homes (the three houses, their show tanks, the food terrace, do everybody's feet touch the ground: zh00..)
Tools/run.sh -tf_test zootown          # the zoo as you drive up to it from the town: every animal whole and in its pen, cabins on the rides, nothing left behind by the far-view system (zt01..): ZOOTOWN OK / FAIL
Tools/run.sh -tf_test cavewalk         # the Sea Life cave in the mountain: pictures and a walk through all of it, feet on the floor, never stuck (-tf_what pics|walk|speed|film): CAVEWALK OK / FAIL. `-tf_cave` without a test = walk round in it yourself
Tools/run.sh -tf_test nursery          # the Reef Nursery: pictures, the walk down to the pens, railings, rent, tide, a pair, eggs, save, hatch, wishes, Sea Life's tub, bags in the van (-tf_what pics,walk,rules,light): NURSERY OK / FAIL
TF_MODE=pen Tools/lan.sh               # the nursery with two players: the guest joins late, sees the rented pen with its eggs, rents the next one: PENHOST OK, PENJOIN OK, identical "state" lines
Tools/run.sh -tf_test cart             # golf carts at the zoo: load both decks, get in, drive through the gate to the house, carts stay outside, unload (ct01..): CART OK / FAIL
TF_MODE=cart Tools/lan.sh              # two players: the guest joins late, sees what lies on the cart, rides along: CARTHOST OK, CARTJOIN OK, identical "sums"
Tools/run.sh -tf_test look             # town check-up: every plot from front and side, road joints, crossings, doors (-tf_what lots,sides,roads,nodes,doors); prints "lots N, doubtful N" and DOORS OK / FAIL
Tools/run.sh -tf_test roads            # do the streets join? looks straight down on every 12 cm of every street (holes, grass, steps, open edges, ways in, things on the lanes) + map.png of the whole town (-tf_what net,scan,drive,sites,map,nodes; -tf_loc N = town round a job; -tf_at "x,z;x,z" = pictures of places): ROADS OK / FAIL
Tools/run.sh -tf_test plots            # is every property closed off? borders, fences through things, one green, can you walk out everywhere (+ reach.png), pictures, the van's way out of every job (-tf_what edge,clash,green,walk,views,drive; drive takes -tf_from / -tf_to; views -tf_spot "x/z/toX/toZ" = one place): PLOTS OK / FAIL
Tools/run.sh -tf_test park             # Sea Life Bay (job 18, the cave): today's tanks, dive in / scrub / climb out, pole tools, visitors (pk01..; -tf_shots 1 = pictures only; -tf_main 1..4 = which big tank): PARK OK / FAIL
TF_MODE=park Tools/lan.sh              # Sea Life Bay with two players: dive, pole sponge; PARK HOST OK, PARK CLIENT OK, identical "sums"
Tools/run.sh -tf_test terrain          # the land from the air, land collider = mesh, walk up the trail, lookout deck, how far you get (tr01..tr09): TERRAIN OK / FAIL
TF_W=2560 TF_H=1440 Tools/run.sh -tf_test ui -tf_shotname r1440   # every menu + phone app
python Tools/sheet.py Tools/out/sheet.png "Tools/out/shots/t*.png"  # contact sheet to review many shots at once
Tools/run.sh -tf_test tools            # level-gated tool purchase: refused, bought, usable (u01..u03): TOOLS OK / FAIL
Tools/run.sh -tf_test selltank         # sell an empty display tank (v01..v02): SELLTANK OK / FAIL
Tools/run.sh -tf_test move             # move a display tank on the 25 cm grid: ghost ok / blocked, refused spot, fish ride along (mv01..mv03): MOVE OK / FAIL
Tools/run.sh -tf_test caught           # pocket a fish while a customer watches (w01): CAUGHT OK / FAIL
Tools/run.sh -tf_test water            # bucket starts empty, scoop, fish in, throw = spill + flopping fish, bag bursts, tank overflow, mop (wa01..wa05): WATER OK / FAIL
Tools/hostquit.sh                      # host quits mid-job, the client lands on the error screen (x01): HOSTQUIT OK / FAIL
Tools/run.sh -tf_test town             # town: drive the van, clipped trailer, buy in all 3 stores, repair desk, custom tank order, cargo unload, city aerials, traffic turns (t01..t22): TOWN OK / FAIL
Tools/run.sh -tf_test jobtown -tf_loc 1 # jobs in town: aerial of the lots, beacon, drive into the job's driveway (loads it), drive home to finish (j01..j06): JOBTOWN OK / FAIL
Tools/run.sh -tf_test decor -tf_page 1 # the Ocean Assets models as tank decor (oc01..oc06): DECOR OK / FAIL
Tools/run.sh -tf_test carry          # carrying: box / tank box two-handed, bucket / case / sack / fish bag by the handle, decor / plant / gear in the palm, first person + outside view, bucket swing (cy01..cy09): CARRY OK / FAIL
Tools/run.sh -tf_test windows        # every window pane sits on a wall of its own room (wn00..wn03): WINDOWS OK / FAIL
Tools/run.sh -tf_test shapes           # custom tank shapes: spec io, all 8 shapes in the shop, bent-glass dirt + sponge, designer (z01..z06, zs0..zs7): SHAPES OK / FAIL
Tools/run.sh -tf_test pad              # virtual gamepad: walk, look, RB tool, pad prompts, View phone, stick cursor, A click, scroll, B, Menu (pd01..pd03): PAD OK / FAIL
Tools/run.sh -tf_test shrink           # shrink ray solo: dive in, pull snails, chip crust, scrub inside glass, climb out, shrunk on top of the tank = swim, growth + save (sh00..sh09): SHRINK OK / FAIL
Tools/run.sh -tf_test ride             # tiny diver drives the Sunken Car, rows the Rowboat to the surface and parks it afloat, opens + shuts a chest (rd01..rd08): RIDES OK / FAIL
Tools/run.sh -tf_test packs            # gallery of the art baked from Asset Store packs (trees, plants, ship decor): gp01..gp08, PACKS OK
Tools/build.sh TF.TFPackArt.Import     # bake the locally imported packs into Resources/PackArt (+ Pandazole decor); git-ignored
Tools/run.sh -tf_test decor            # the 13 crystal / mineral / shell / coral / rock models in a tank, outside + tiny shots (de01..de06): DECOR OK / FAIL
Tools/shrinklan.sh                     # host zaps the client, carries them, throws them ([RMB]), picks them up, drops them in a tank; client clears it and climbs out: SHRINKLAN OK + SHRINKJOIN OK
Tools/run.sh -tf_test bench            # repair bench: unscrew, hand scrub, BZZZT with a bad part in, scrap, kit, rebuild; 4 devices + a service (rb01..rb07, rh01..rh07): BENCH OK / FAIL
Tools/run.sh -tf_test outline          # 4 views x 6 shots, camera nudged 4 mm per shot; python Tools/flicker.py prints the % of pixels flipping
Tools/run.sh -tf_test tanklife         # snails / lime seated on real surfaces, bucket fish swim forwards, feeding, NPCs step aside: six OK lines
Tools/run.sh -tf_test care             # shop shelves + fish care: put up, stock, blocked spots, top up, customer, overnight, pack, save (ca01..ca18): CARE OK / FAIL
Tools/run.sh -tf_test putup            # tank backdrops: buy, put up, swap, scrub the wall, a new floor, save + load, shop pages, designer, store gallery (pu*): PUTUP OK / FAIL
Tools/run.sh -tf_test backs            # every backdrop in a home tank (bk_*, bc_*); -tf_what floors = the floors (fl_*), items = sacks / panels, sizes = all of them in 16 tank sizes and shapes: SIZES OK (-tf_from -tf_to -tf_shape -tf_w/-tf_h/-tf_d cm -tf_dirty 1)
Tools/run.sh -tf_test tour -tf_clean 1 # every tank of every place wiped clean, one picture each (tk_LL_N)
TF_MODE=back Tools/lan.sh              # two players: the client puts a backdrop up and scrubs it: BACKHOST OK, BACKJOIN OK, identical "sums"
Tools/run.sh -tf_test terra            # a terrarium from the box to the first night: gear, decor, animals, climate, food, spray bottle, net, carrier, droppings, save, phone, designer (te*): TERRA OK (shop) / FAIL
                                       # -tf_what mess (droppings and rubbish by hand, crosshair and [E], in tanks of every height, tm*), stroll (shrunk inside: walk, bag droppings, out, hunted, bitten, one arm short, ts*), job | setup (-tf_loc N -tf_biome 0..2: a whole terrarium job, tj*), store (Scales & Tails, st*), animals (an_NN, -tf_from -tf_to), sets (every wall and floor), items, sizes,
                                       # old (-tf_slot N: does a copy of an older save still load)
TF_MODE=terra Tools/lan.sh             # two players: the client lets animals in, sprays, feeds, wipes: TERRAHOST OK, TERRAJOIN OK, identical "sums"
Tools/run.sh -tf_test scape            # the 16 finished aquascapes, front + side (sc_NN, sd_NN; -tf_from -tf_to), build time, triangles: SCAPE OK (pics) / FAIL
                                       # -tf_what fit (what sticks out of the glass, no pictures), items (every piece), build (-tf_scape N: by hand, snap, reward, save), job (-tf_from -tf_to: a job with each, can all dirt be reached), store
TF_MODE=scape Tools/lan.sh             # two players in a job with a full tank: same pieces, same dirt from the first second, the client scrubs: SCAPEHOST OK, SCAPEJOIN OK, identical "fresh" and "late" sums
Tools/run.sh -tf_test viv              # the nine finished vivariums with everybody at home: front, side, water line, each animal close up (va_ vb_ vc_ vd_N; -tf_from -tf_to), company, climate, what sticks out of the glass: VIV OK (pics) / FAIL
                                       # -tf_what shop (from the box to a whole little world), job | setup (-tf_loc N -tf_scape 16..24), store (Scales & Tails). Where each turns up as a job: scape -tf_what job -tf_from 16
TF_MODE=viv Tools/lan.sh               # two players: the guest fills the pool, lets crabs, fish and shrimp in, feeds them: VIVHOST OK, VIVJOIN OK, identical "sums"
Tools/run.sh -tf_test vet              # treatment jobs: level gate, letters, 600 offers, then a whole job per illness, wrong bottle first (vt*; -tf_from -tf_to 1..6 = which): VET OK / FAIL
Tools/run.sh -tf_test wish            # dream tanks (style score) and twists: board, save, order, runaways, VIP, flood, rush (wi*; -tf_what board | style | runaways | vip | flood | rush): WISH OK / FAIL; TF_MODE=wish Tools/lan.sh = two players
Tools/run.sh -tf_test sky             # clock, light and weather: rules, save, pictures by day / night / rain / fog, a job in the evening, a night job (sk*; -tf_what rules | day | weather | job): SKY OK / FAIL; TF_MODE=sky Tools/lan.sh = two clocks
Tools/run.sh -tf_test traffic         # zebra crossings, the van at red and green lights, the car wash (tr*; -tf_what walk | lights | wash | quarters = is there life in the suburbs): TRAFFIC OK / FAIL; TF_MODE=traffic Tools/lan.sh = two players at one wash
TF_MODE=vet Tools/lan.sh               # two players at one patient: the guest takes a remedy out of the case and gives it: VETHOST OK, VETJOIN OK, identical "sums"
Tools/run.sh -tf_test voice            # voice chat: codec, a line that loses every tenth packet, the microphone test, options tab, choosing the talk key (vo*; -tf_what sound | pages, -tf_wav FILE): VOICE OK / FAIL
TF_MODE=voice Tools/lan.sh             # two players talk: key not held = nothing sent, held, from which side, open microphone, mic off, mute (vh*, vj*, *_heard.wav): VOICEHOST OK, VOICEJOIN OK
Tools/voice/bench.sh codec sp0 sp1     # the voice's sound without Unity: kbit/s, error, noise suppression, learning the tables (all of it: docs/VOICE.md)
Tools/run.sh -tf_test vansign          # the lettering on the van and the water trailer, both sides: does every line stay inside its field (van_*): VAN OK / FAIL
Tools/run.sh -tf_test meadow           # grass, high grass, flowers, bushes in town, on the hill and at jobs: how many, how long planting takes, none on asphalt (md_*): MEADOW OK / FAIL
Tools/run.sh -tf_test photo            # photo mode: empty screen, 4K / square / wide pictures, blur, filters, time stands still, everything back (ph_*): PHOTO OK / FAIL
Tools/run.sh -tf_test perf             # ms per picture and what each part of it costs, 0-8 finished tanks, stores, street, sizes, levels (pf_*, pq_*); add -force-device-index 1 for the PC's other graphics card
                                       # -tf_what quick | parts | tank | census | big | places (the meadows; with -tf_loc 5,8,11 every room of these jobs, and what the grass costs; -tf_groups 1 = what each kind of thing in the town costs); -tf_what sight (-tf_from -tf_to = job places) = does hiding what can't be seen show: SIGHT OK / FAIL
Tools/run.sh -tf_test room             # the shop's decoration: starter set, hang / stand / tilt, blocked spots, playing with it, taking down, selling, charm, save (rm*): ROOM OK / FAIL; -tf_what gallery = every piece (rg*, rh_*)
TF_MODE=room Tools/lan.sh              # two players: the guest hangs up a picture, plays the bass, takes the clock down: ROOMHOST OK, ROOMJOIN OK, identical "sums"
Tools/run.sh -tf_test dress            # what hangs and stands in the job rooms: nothing over a door, a window or something else, a picture of every dressed wall (dr<place>_<room><F B L R>; -tf_loc 5,7 ; -tf_pics 0): DRESS OK / FAIL
Tools/run.sh -tf_test rooms            # how many rooms every job has and how full they are: a floor plan of each in run.log, the biggest empty circle (-tf_loc 5,7 ; -tf_pics 1 = every room from two corners, ro<place>_<room>a/b): ROOMS OK / FAIL
Tools/seq.sh models                    # writes the game's own models to Tools/out/t_models/models: the sitters for the paintings (Tools/art)
Tools/run.sh -tf_test looks            # every wallpaper and floor, shop and back room, + the Interior tab (lk_*; -tf_from / -tf_to): LOOKS OK / FAIL
Tools/run.sh -tf_test toollook -tf_what hand # every hand tool in every tier (th_*); -tf_what use = sponge, brush, vac, net at work (tu_*); water = siphon, washer, hose, mop (tw_*): TOOLLOOK OK / FAIL
TF_MODE=tool Tools/lan.sh              # two players: the client uses every tool, the host watches (tc_*): TOOLHOST OK, identical "sums"
TF_MODE=five Tools/lan.sh              # two players: high fives (who's first, both at once, tools, a box, too far away; from both eyes and the side: five_N_h/j0..3): FIVEHOST OK, FIVEJOIN OK; TF_MODE=fivechars = all twelve characters in pairs
Tools/run.sh -tf_test zfight           # lists faces that share a plane (z-fighting), those in sight first (-tf_what props = every model on its own; -tf_from -tf_to = places, 0 = shop and town)
python Tools/blender/check_out.py      # are parts of the Blender models inside out (the game draws only the front of a face, Blender shows both): INSIDE OUT 0 OK / FAIL
Tools/radio.sh                         # the radio in seven parts, one after the other, aloud (~6 min): every song audible, rotation, knobs, day / night / chase, pictures, two players in sync: RADIO OK per part, RADIO SYNC OK
Tools/run.sh -tf_test title            # title screen screenshot + does a pointer hit every menu entry: MENU OK (-tf_ui 1.25 = another UI scale, works in every test)
Tools/run.sh -tf_test showcase|fish    # tank showcase / fish gallery (-tf_page N)
Tools/run.sh -tf_test chars            # everybody who isn't a player: rows, next to the players, walks, gestures, hits, sitting, faces (ch0..ch8): CHARS OK / FAIL. In parts: -tf_what cast,town,walk,ways,hits,sit,faces
Tools/run.sh -tf_test talk             # the townspeople's voices (all there, right mood, lips, loudness) and where their words stand on the screen (ta_*; -tf_what voices | labels): TALK OK / FAIL
Tools/run.sh -tf_test lines            # tubes and cables on 22 tanks with every kind of gear (li_*; -tf_from -tf_to); -tf_what places = on every tank of the shop (0) and the jobs (lp_*): LINES OK / FAIL
Tools/run.sh -tf_test swim             # do fish swim through things: six full tanks, how much of the time each is inside something, and a rock dropped on one (sw_*; -tf_only N = the same tank six times); -tf_what corners = can you see through the glass corners (co_*): SWIM OK, CORNERS OK / FAIL
Tools/run.sh -tf_test breed            # fish families: rules, eggs, colours, hybrids, Fishdex rewards, the special of the day (br*; -tf_what rules | tank | look | dex): BREED OK / FAIL; TF_MODE=breed Tools/lan.sh = two players at one nursery
Tools/run.sh -tf_test nest             # terrarium families: rules, nest + incubator by hand, shy customers, the four hybrids, Fishdex (ne* nh* nl* nd*; -tf_what rules | eggs | shy | look | dex): NEST OK / FAIL; TF_MODE=nest Tools/lan.sh = the friend hatches and strokes
Tools/run.sh -tf_test fish -tf_morph 2 # the fish gallery in one colour (1 albino, 2 golden, 3 neon, 4 galaxy)
Tools/run.sh -tf_test cars             # every kind of car on a stage and in the traffic (cr0..2, cr_t0..4, cr_park): CARS OK / FAIL
Tools/run.sh -tf_test sign             # the open / closed sign at the shop's door, by hand from both sides (sg00..05): SIGN OK / FAIL
Tools/run.sh -tf_test folk             # the same people in the game: every shopkeeper at the counter, 12 walkers, shoppers (fo*): FOLK OK / FAIL
Tools/run.sh -tf_test heroes           # the 12 playable characters: line-ups, portraits, 6 expressions, walk, sit, wave, dance, tool, swim (hr_*); -tf_from 8 / -tf_to 11 = a range, -tf_only N = one
Tools/run.sh -tf_test pick             # character select, each character picked once (pick0..pick11)
Tools/lan.sh                           # host + client on one PC: van ride (VAN SYNC OK), then a job; "sums" lines must be identical
Tools/run.sh -tf_test netui            # host addresses (pause, Crew app) + join to a dead IP: readable error, NETUI OK
```
* `TF_JOBS=8 Tools/build.sh` = fewer worker processes: use it when memory is short ("out of memory" from the shader compiler, the importer or bee: something else holds the RAM and the page file can't grow).
* `TF_BUILD_DIR=<dir>` builds / runs a separate copy (e.g. `Build/Test`). Tests use game port **47790** by default
  (`TF_PORT` changes it). Never run them on 47770 while the owner's game is open: test clients joined the owner's
  running game once (since fixed: solo games now refuse joins).
* `TankFlippers.exe -tf_visit <loc>` (no test, the game stays open and playable): a fresh level 13 game in hidden slot 7, straight
  at that job location. For looking at a place without playing up to its level (18 = the Sea Life cave).
* **No window:** `Tools/env.sh` starts the game with `-batchmode`; `Core/Offscreen.cs` then draws the world and the interface into
  textures only when `Boot.Shot` asks for a picture (Unity draws nothing by itself without a window) and lays them over each other (any size, 4K too), silent, 30 fps.
  `TF_WINDOW=1` = a real window (needed for `pad`). Use `Offscreen.Width / Height`, never `Screen.width / height`; new canvases
  only through `UIKit.MakeCanvas`.
* Output goes to `Tools/out/` (git-ignored): `build.log`, `run.log`, `host.log`, `join.log`, `shots/*.png`.
* **Batch mode fails if the Unity editor has the project open.** Close it, or test inside the editor.
* Always **look at the screenshots** (Read the PNGs) after visual changes. Bugs hide there.
* `build.sh` prints `error CS…` lines; `run.sh` prints `[TFTest]` log lines, exceptions and errors, but only the first 60 (`TF_LINES`): a long test's FAIL can be further down. `seq.sh` shows every one.
* Launch args (`Boot.Arg`): `-tf_test <mode>`, `-tf_shotdir <dir>`, `-tf_shotname`, `-tf_char <0-11>` (works in every test),
  `-tf_joindelay <s>`, `-tf_page <n>`, `-tf_dirty <0-1>`. Explicit `-screen-width` skips saved display options.
* Automated checks live in `Scripts/Runtime/Tests/` (one file per subject, all parts of `TestBot`): put a new one into the file it belongs to
  and add a `case` in `GameRoot.Start`. Helpers (`TestBot.cs`): `WaitGame`, `JobTanks` (a job's own tanks: `w.tanks` has the show tanks in it, too, and grows while they are set up), `LookFrom`, `FaceTank`, `FirstTank`, `FindProp`, `Cmd(w => …)`, `Boot.Shot(name)`,
  `In.FakeLMB/FakeRMB` (hold mouse buttons), `HUD.CloseAllPopups()`, `Phone.I.GoPublic(appIndex)`.

## Where things are, and how the code is written
`Assets/TankFlippers/Scripts/Runtime/`, one folder per subject; a class that got too big is `partial`, one file per theme, and every file starts with a line that says what is in it.
```
Core/                start (GameRoot, Boot), options, sessions, sound (Sfx, Music, Radio), voice chat (VoiceChat/), pictures without a window (Offscreen), what isn't drawn (Sight)
Net/                 NetBoot, NetGame, NetPlayer, NetHelp, Wire (the binary format)
Data/                the lists: FishDB, CritterDB, ItemDB (+ ItemDef, CustomTanks, ScapeItems, VivItems), Plants, Community, FishBay
Game/                rules without a world: Jobs, Meta (the save), Scapes, Shelves, ShopLook, Trophies, Workshop, Bench
Game/World/          the running world. World = state, WorldTypes (ops + runtime types), WorldApply (events), WorldCommands (what players ask for), WorldServer (server tick),
                     WorldJobs, WorldSave, WorldSpawn, WorldCatch, WorldStations, WorldLoading, and one file per mechanic (WorldWater, WorldTiny, WorldTerra, WorldHeist, …)
Game/Sky/            the clock, the light and the weather (DayTime), rooms on a map (RoomMap), rain and lamps (SkyView)
Game/Places/         everything you can walk through: Locations (the list), ShopPlace, JobPlaces, Houses, Ponds, Venues, Zoo, SeaCave, Nursery, MoonLake; the town (TownPlan = its map as numbers, Town, TownStreets, Stores, RoadNet, Lots, Gardens, YardGates, Relief, Terrain, Shore, …)
Gameplay/Player/     In (input), PlayerController, CamShake, Carry, HighFive, Fishing, VanDrive, Rides
Gameplay/Tools/      PlayerTools (aim, prompts, one frame) and its parts: ToolsHands, ToolsClean, ToolsWater, ToolsNet, ToolsStations, …; WorldTool, ViewModel, Hoses, DirtSurface
Gameplay/Animals/    FishSim, CritterSim, TerraMap, their views, Npc + NavGrid
Gameplay/Views/      things that move or change by themselves: props, puddles, shelves, town traffic, cave, zoo, night
Art/                 Kit (MB mesh builder, Mats, Tex, LookTex, Fx, Ink), Animals, Characters, Places, Props, Tanks, Tools
UI/                  Kit (Skin, UIKit, icons), Hud, Menus, Phone
Tests/               the automated tests (TestBot + one file per subject)
```
* **Layout** (`.editorconfig`): 4 spaces, braces on their own line, **one statement per line, at most 140 columns** (200 in data tables like `ItemDB`). Two short statements that belong together may share a line inside one pair of braces.
* **Big switches are tables of contents:** the `case` only calls a method (`OnHold(…)` for a command, `ApplyTankSpawn(…)` for an event, `BuildBucket(…)` for a model). Write new ones the same way.
* **A long method gets split where its section comments are:** name the part after what it does, one `<summary>` line if the name doesn't say it all. Values that travel together are a small struct
  (`PlayerTools.Aim` = what the crosshair ray met, `Touch` = what a cleaning tool touches).
* New file: put it into the folder of its subject and commit the `.meta` that Unity makes. `GameRoot`, `NetGame` and `NetPlayer` are referenced by the scene / prefabs: keep their names and `.meta` files.
* `git config blame.ignoreRevsFile .git-blame-ignore-revs` makes `git blame` skip the commit that only changed the layout.

## Architecture in one page
* **One scene** (`Assets/Scenes/Main.unity`) with one GameObject running `GameRoot`. Everything else
  (meshes, materials, textures, UI, audio, net prefabs' visuals) is created in code at runtime.
* **Boot:** `GameRoot.Awake` → `Options.Load`, `Boot.SetupRendering` (camera, sun, post, outline),
  `Options.ApplyDisplay`, `UIKit.EnsureEventSystem`, `Sfx.Init`, `Menus.Create`. `Start` shows the title or runs a TestBot mode.
* **Radio** (`Core/Radio.cs`, `RadioDB.cs`): all music. `Music.Play(kind)` only says what kind of place this is (`Radio.Area`: 6 =
  night job, 7 = title, anything else = day: the song simply goes on). The host is the DJ (`Direct`: shuffled bag per station,
  jingles, night and chase songs) and sends a `Cue` (`Op.Radio` 60: station, song, seconds) that every peer plays from the same
  second (each cue carries the host's clock, guests keep the largest lead of the last ten: a cue read late after a hang moves nothing); guests turn knobs with `Cmd.Radio` (90). On / off (`Radio.On`, PlayerPrefs) and volume are personal. The song files are
  in `Resources/Music` (streamed, import settings by `Editor/TFMusicImport`), their FL Studio projects and scores in `Tools/music`
  (README there: how to change or add a song). The old synthesized loops (`Music.Loop`) are the hold-music station.
  `Radio.Beats / Pulse / Bar(i, n)` = beat clock and spectrum for anything that should move to the music (boombox
  `Gameplay/Views/RadioProp.cs`, the dance emote, `EqBars`). UI: `UI/Kit/RadioCard.cs` (now playing), `UI/Phone/PhoneRadio.cs`, sleeves in `UI/Kit/CoverArt.cs`.
* **Session** (`Core/Session.cs`): host / join / leave, save slots (`persistentDataPath/slotN.tfsave`), autosave.
  Solo play = a host bound to localhost. `Join` builds the town first (`Session.Preparing`, `Locations.TownReady`), then connects: whoever stands still for more than `DisconnectTimeoutMS` (20 s) after connecting is thrown out.
* **Networking** (`Net/`): `NetBoot` owns the NetworkManager and Unity Transport (game port **47770**,
  LAN discovery UDP **47777**). `NetHelp` does addresses per network (LAN / Hamachi / Tailscale), directed
  broadcasts, the readable join error and the elevated firewall rule. `NetGame` is the single replicated object; `NetPlayer` is one per player
  (owner-simulated movement, 20 Hz unreliable).
  * **Server-authoritative, event-sourced world.** Clients send commands: `NetGame.I.Cmd(bytes)` with a
    `Cmd.*` byte (defined at the top of `Game/World/WorldServer.cs`). The server handles them in
    `World.HandleOne` (`WorldCommands.cs`, one `On…` method per command), writes events with `E(Op.X)…`, and `Commit()` applies them locally. `Flush()` broadcasts
    them to clients, which apply the *same* code path (`World.Apply(op, r)`).
  * Late join: snapshot chunks (`SnapBegin … SnapEnd`). `Meta` (money, xp, day, dex, job, board…) is sent
    whole via `Op.Meta`.
  * Binary format: `Wire.cs` `W`/`R` (`B, Bo, S, U16, I, L, U, F, V, Q, Str, Bytes`). **Reads must mirror writes exactly.**
  * **Dirt** is not event-sourced per pixel: strokes (`Cmd.Strokes`) are applied locally at once (prediction)
    and relayed. Strokes are commutative; every 4 s checksums are compared and drifted surfaces are re-sent (`DirtSnap`).
* **World state** (`Game/World/World*.cs`): `tanks` (`TankRt` → `TankView`), `props` (`PropRt` → `PropView`), `fish`
  (`FishRt` → `FishView`, container `FC`: Tank, Bucket, Net, Pocket, Floor, Bag, Gone), `npcs`.
  `World.cs` holds the state, `WorldApply.cs` the events, `WorldCommands.cs` the commands, `WorldServer.cs` the server tick, `WorldJobs.cs` jobs and
  payout, `WorldStations.cs` the shop's stations, `WorldSave.cs` the save, `WorldNet.cs` sync and NPCs.
* **Town** (`Game/Places/Town.cs` builds it, called from `Locations.Shop`; `Game/World/WorldTown.cs` = van seats / pose / cargo, store
  purchases, repair desk, custom orders; `Gameplay/Player/VanDrive.cs` = driving + chase cam; `Gameplay/Views/TownView.cs` = per-client
  traffic, pedestrians, keepers, price tags, build bay; `UI/Menus/TankBuilderUI.cs` = custom-tank designer). `LocInfo.town` is
  true at loc 0 only. Store shelves/tanks are `Interact` IK.StoreItem / IK.StoreFish with `id` = index into
  `info.storeSlots`. Custom tanks are `ItemDB.CustomTank` boxes whose `content` is a packed spec (`ItemDB.PackSpec`).
  Van seat 0 = driver; the driver streams `Cmd.VanPose`, peers read `World.vanPos/vanYaw` (`Op.Van`).
  * **Road network** (`Game/Places/RoadNet.cs`, `LocInfo.roads`): nodes (crossings with `lights`, roundabouts with `round` radius)
    and edges (polylines). `Lane(edge, fwd)` = the right-hand lane, `Turn(node, …)` = the path through a junction,
    `LightState(node, ns, t)` = the shared light cycle. `Town.Streets` draws asphalt and kerbs from it,
    `Game/Places/Junctions.cs` the crossings and the roundabout from the real road ends. `Game/Places/Lots.cs`: `PlanLots` picks the plots
    BEFORE the relief is final (every plot becomes a level pad), `Buildings` builds on them, `BuildStepWall` closes height
    steps (rects in `taken` must stay free; `keepFree` for bus stops / store fronts). Check changes with `-tf_test look`;
    `Locations.LightHeads` places the light poles (art in Town, lit lenses in `TownView`).
  * **Tank shapes** (`Art/Tanks/TankShape.cs`, `TankSpec.shape`): outlines grow outward from the inner box `spec.size`, so
    fish, gravel, decor and pane ids are unchanged; only meshes follow the outline. Bent panes set
    `DirtSurface.mapper` (world point → unrolled pane coordinate) and the glass shader then uses the mesh UV.
* **The map of the town** (`Game/Places/TownPlan.cs`, town space, the shop's front door at 0, 0): junctions (`PlanNodes`, each with its height and kind), roads (`PlanRoads`: from, to, name, bends; a `*` = country road without houses), where a road may climb
  (`PlanSlopes`), the outline of sea and land (`SeaPoly`, `LandPoly`). Everything else follows from it: move a street there and lots, gardens, ground, traffic and lights move along. Three suburbs (Hillcrest north, Willowbrook west, Coral Cove at the beach)
  round a flat core. `Plan2D.cs` = turned rectangles (`Box2`), plots with four corners (`Quad2`), quick look-up (`BoxMap`), numbers on a lattice (`Field`). `Shore.cs` = water, quay, piers, beach. After any change: `roads`, `plots`, `terrain`, `jobtown`.
* **Jobs in town** (`Game/Places/Sites.cs`): the day jobs 1–13 stand on lots all over the core and the suburbs (`SiteTable`). At the shop the town builds every site as scenery (`BuildScenerySite`: a
  `Scenery` root, the job's own builder with `Scenic` set: no `Lights`, point lights, van, light switch or `Interact`).
  At a job, `BuildJobInTown` builds the job at the origin as always and the shop + town + other sites under a
  `TownFrame` that puts the job's lot at the origin; town data (roads, walk lanes, keepers, drive area, the shop's van
  spot `info.homeSpot`) is moved into root space. `lotClip` clips the job's lawns to its lot and skips its own street,
  sidewalks, neighbours and street lights (the town's are there). Driving the van into the accepted job's driveway
  (`WorldTown.Arrive`, server) runs `GoToJob`; driving into the shop's driveway at a job runs `FinishJob`. The phone /
  van [E] still quick-travel. `TownView.Beacon` marks where to drive. `World.AtShop` (= in town at loc 0) guards cargo,
  stores, the parts counter and custom orders; `InTown` alone only means the van drives. `-tf_townjobs 0` = old worlds.
  Night jobs (14, 15) stay separate worlds. The **big venues** (16 Castellane Manor, 17 Wildwood Zoo, 18 Sea Life Bay;
  `Locations.IsVenue`, 16 and the zoo's Rainforest House built in `Game/Places/Venues.cs`, the zoo grounds in `Game/Places/Zoo*.cs`, 18 in `Game/Places/SeaCave*.cs`) are day jobs on wide lots at the edge of the town (`SiteHW` = the lot's half width).
  `Venues.cs` helpers: `Slab` (a raised floor), `Stairs` (steps + a smooth player ramp), `Rail`. `Locations.Massive(18)` jobs never drain. Venue
  visitors (`WorldNet`, NPC kind 1) wander between tanks. Big tanks: `TankView.DistTo` (distance to the glass, used by the
  net), `DeepReach` (extra brush / vac reach in tall tanks), `PlayerTools.VolMul` (hoses and siphons move litres).
* **Rooms behind the job houses** (`Game/Places/Houses.cs` = walls, doors, lamps of a wing; `Rooms.cs` = what stands in them; `Clinic.cs` = the dentist's): a job builder calls `Wing(root, info, backZ, depth, height, ext, look,
  rooms, seed)` BEFORE its main `Room(…)`, sets `st.ext.plain = 2` and adds `WingDoors(…)` to the main room's openings. A new kind of room = a `RoomKind`, a method in `Rooms.cs` that gets a `Fit` (`Back`, `Left`, `Right`, `Put`, `Sign`,
  `win`, `spot`) and returns its `RoomStyle`, a line in `Furnish`. `Cubby(…)` = a small room inside a hall (zoo, Sparky's; it can have two doors), `PondHouse` = the garden houses. `info.wing` lists every room, `info.roam` the spots where people stand.
  `Halls.cs` = what stands in the middle of the big halls, one method per place, called after the builder and before `Dress`: `Piece(…).Solid(x, z, w, d, h)` / `.Round(x, z, r, h)` give a model colliders that fit (people walk round them). No numbers from the shared seed.
* **Meadows** (`Gameplay/Views/Meadow.cs`, `TF_Grass.shader`, models `p_meadow.py`): grass is not made of objects: round the camera beds of blades are planted from the ground's colour and place, drawn instanced in
  `RenderPipelineManager.beginCameraRendering` (what is issued anywhere else is missing without a window). `Meadow.Grow(root)` after a place is built; quality levels set the radius. It bends away from whoever walks through.
* **Photo mode** (`Gameplay/Player/PhotoMode.cs`, `UI/Hud/PhotoBar.cs`): [K]. Blur and film grain live in the volume profile `Resources/Materials/PhotoLook.asset` (made by `TFSetup.EnsurePhotoLook`): URP strips every post effect that no
  profile asset uses, so an effect that is only switched on in code does nothing in a build.
* **Zoo** (loc 17; 120 × 168 m, zoo space: +z = street, −z = back, gate at z 88, houses round z 0): `Zoo.cs` (gate, the older pens; fence helpers `LogFence` / `GlassFence` / `RockWall` carry colliders up to 5 m), `ZooMore.cs` (the later pens), `ZooWays.cs`
  (footpaths, cobbled lanes, signposts; `OnZooPaving`), `ZooFront.cs` (hedge, car park, cart row and gates), `ZooLake.cs`, `ZooSky.cs` (cable car, food terrace). `Art/Animals/ZooArt.cs` makes the older animals (`Build(kind)` = a rig with moving parts, `Statue` = baked into a
  mesh; coats are small painted textures), `ZooArtBlend.cs` the ones from Blender (`z_zoo.py`), `Gameplay/Views/ZooView.cs` + `ZooMoves.cs` + `ZooLife.cs` (keeper's round, cabins, butterflies, the board and beam to today's house) move everything on every peer for itself
  (`Add(kind, mode, area, …)`; not networked, nothing in the game may depend on where an animal is).
  * **Three houses** (`ZooHouses.cs`; `info.homes`, `TankSlot.home` 0 Rainforest House = aquariums, 1 Terrarium House, 2 Vivarium Dome): `LocInfo.HomeOf(job)` = today's house, `info.SlotsFor(job)` = its tanks. **Every loop over a job's tank slots goes over `SlotsFor(j)`, not `tankSlots`.**
    All other tanks are show tanks (`TankRt.show`, `World/WorldZoo.cs`): spawned step by step after the arrival (`ShowTick`; tests wait for `World.ShowReady`), and left out of everything that counts for the job.
* **Golf carts** (`info.carts`, `info.cartArea`): `Game/World/WorldCart.cs` (server: seats, poses, `Cmd.CartSeat` 79 … `CartHonk` 83, `Op.Cart` 54), `Gameplay/Player/CartDrive.cs` (the driver's peer simulates, the others follow), `Gameplay/Tools/ToolsCart.cs`, `Art/Places/CartArt.cs`.
  A thing on a cart is an ordinary prop with `PropRt.cart` = cart * 10 + spot (−1 = on none; spots 0–3 lower deck, 4–7 upper, 8 / 9 = a whole deck for something big): whoever moves, takes or removes a prop has to go through the same code as before, which clears it. Poses of the carts are not saved.
* **Gardens** (`Game/Places/Gardens.cs`, part of `Locations`): who owns which land. `PlanGardens` (end of `Plan()`) lets every building's plot grow to
  its neighbours, `Estates()` lists the big lots by hand (with their openings), `Mown(x, z)` = inside a plot (short grass, `landMown`; the colour is the
  same everywhere). `TownFences` closes them all, `SiteFence` a job's lot (`SiteStyles` = which fence belongs to which job). The builder `Fences` ends a
  fence by itself at buildings, trunks, shelters (every `Solid`) and never puts two on one line. The fences themselves are in `Art/Places/FenceArt.cs`,
  gates are `AutoDoor.Gate`. `YardGates.cs` looks at the whole plan before the fences go up and gives every yard without a way out a gate into the next one. A new store, car park or stairway needs its opening in `Estates()`; a new job its style in `SiteStyles`. Trees keep off the
  borders with `OnBorder`. Check with `-tf_test plots`.
* **Doors** (`Gameplay/Views/AutoDoor.cs`): `AutoDoor.Hang(...)` in a doorway; `HouseArt.Exterior` does it for every building
  (`ExtStyle.doorLeaf = false` for an open arch). They open for players and NPCs near by, have no collider and are local.
* **Sea Life Bay** (loc 18): a cave in the mountain. `Cavern` = solid rock as a distance field: a shape says how deep in the rock a point is (rooms, tunnels, windows and basins are cut out of it), the skin gets boulders, the result is meshed in chunks on
  worker threads; `Hit` finds where a lamp or a coral can sit. `SeaCave.cs` = the plan (halls, galleries), `SeaCaveRooms.cs` / `SeaCaveFront.cs` / `SeaCaveArt.cs` = what stands in it, `SeaCaveTanks.cs` = its tanks (today's and the show tanks),
  `Gameplay/Views/CaveLife.cs` = who swims there and which zone is awake. Lamps behind glass light only layer `Wet`. `Art/Animals/SeaGiants.cs` holds the meshes of the big swimmers (shark, manta, turtle, jellyfish).
  A **giant tank** is an ordinary tank with `TankSpec.big` = K: the `TankView` is built at normal
  size and scaled by K, so all tank-local code (dirt, fish, decor, growths) is unchanged. Use `spec.WorldSize`, `v.RimWorld`,
  `v.FrontPoint`, `World.TankLitres`; anything measured in metres next to a giant has to be divided by `v.K`. `TankSlot.title /
  fish / fishN / decor` set it up, `TankRt.show` = clean show tank (not part of the job), `Jobs.ParkToday(seed)` = today's
  tank. Outside work: `Gameplay/Tools/ToolsGiant.cs` (pole tools, [E] dive in). Inside: the shrink diver's code at full size
  (`World.BigDiver`, `Cmd.Tiny` sub 12 in, sub 5 out). Lifts: `LocInfo.lifts`, `Cmd.Lift` (67), `Op.Lift` (45).
* **Reef Nursery** (`Game/Places/Nursery.cs`, at the beach of Coral Cove): six pens in the sea where players breed fish. Rules and prices in `Data/SeaPen.cs`, server side in `Game/World/WorldPens.cs`. A pen is a shop tank with `TankRt.Pen`: it belongs to the
  save (`Meta.pens` = which are rented) and breeds like any other, but the tide cleans and fills it and nobody buys out of it. **What is meant for the shop's display tanks only (customers, moving, selling, prices) has to ask `TankRt.Display`, not `shop`.**
  `FishRt.bred` = born here (worth more to Sea Life Bay). Selling away from the shop goes through `SellFishTo`, fish travel home as bags in the van (`BagForTheRoad`).
* **Relief** (`Game/Places/Relief.cs`, part of `Locations`): the town is NOT flat. `LandH` / `LandY` give the ground height, road
  edges carry `RoadNet.Grade` profiles, level lots are `Pad`s (stores, park, job lots via `SiteLotTown`), and between them the land is pulled
  to the height of whatever is near (the heights come from `PlanNodes`). Never assume y = 0 in town space: use `Locations.GroundY(info, root, p)` for walkers, cargo and props.
* **Terrain** (`Game/Places/Terrain.cs`, part of `Locations`): a 5 m height lattice round the town (`LandH` = the analytic height,
  `LandMeshH` = the rendered triangle height, `LandY` = where to stand things: **always place on `LandY`**, never `LandH`).
  The settled land is `LandPoly` (x −452…494, down to the sea at z −390), hills and forest begin where it ends, with a `LandCollider`; the walls round it are 120 m tall. `TrailCtl` / `TrailDist` = the Wildwood Trail,
  `InView` = the open meadow below the `Lookout` deck, `HillWood` places the hill's trees, rocks and logs from its own seed.
  Far mountains, rock, snow and haze are vertex colours (no fog). The camera's far clip is 1100 m.
* **Heists** (`Game/World/WorldHeist.cs` server, `Gameplay/Tools/ToolsHeist.cs` client): `info.heistDoors` with states DoorLocked / Open
  / Broken / Shut (`Op.Night` sub 4), residents (Lady Goldfinch, Jenkins) as roaming NPCs that lock doors, answer the
  doorbell and call the police when they see a player inside (or outside with their fish) or a broken door. `Cmd.Heist` (66).
  Tests set `World.heistBlind` to sneak past.
* **Decorate view** (`Gameplay/Tools/ToolsDecorate.cs`): a held decoration aimed into a tank zooms the camera, fades the panes and
  stands the piece on the gravel; [Q/R] / [Scroll] turn it, [LMB] places. The gravel is a pebble mesh (`TankView.Pebble`).
  `In.FakeHold` (a `Key`) holds a key in tests.
* **Locations** (`Game/Places/Locations.cs`): `Defs` (16 `LocDef`s: 0 the shop, 1–13 day jobs, 14–15 night jobs) plus a builder per location (`Shop`, `Edna`, `Dorm`, …)
  that builds rooms deterministically from a seed on every peer and fills a `LocInfo` (spawns, van, tank
  slots, stations, delivery / sell / bench positions). Use the `Room(...)` wrapper (records footprints so outdoor
  trees skip interiors). `Label(...)` world text is rotated yaw + 180 (TMP faces −Z).
* **Jobs** (`Game/Jobs.cs`): `Jobs.GenerateBoard` (level-gated; tutorial = 1 job), `Task` enum in `Meta.cs`,
  progress evaluated in `World.EvaluateTasks`, payout in `FinishJob` (both `WorldJobs.cs`). `Story` sends phone messages.
* **Data:** `FishDB` (species via `N(name, latin, water, rarity, flavour, blurb)`, price by rarity, weighted
  random pick), `ItemDB` (items: category, price, level `rep`, model `PM`, equipment type, water).
* **Shelves and care** (`Game/Shelves.cs` = spots, sizes, `SlotAt`; `Game/World/WorldShelves.cs` = server; `Gameplay/Views/ShelfView.cs`,
  `ToolsShelf.cs`): a standing shelf is a prop, its spots are numbered by `Shelves.SlotNo` and its shelf code is `CodeBase + prop id` (the built-in gear shelves keep the
  low ones). Care articles (`ItemCat.Care`, `ItemDef.use / units / markup`) are trays, `count` = pieces left. The server refuses
  shelving from more than 5 m away: tests must walk there first.
* **Tank backdrops and floors** ([`docs/BACKDROPS.md`](docs/BACKDROPS.md)): `Art/Tanks/BackArt.cs` / `FloorArt.cs` = the catalogues (saved by position: new ones at the
  END), `BackWalls.cs` one builder per wall, `Game/Places/TankLooks.cs` which place has what. `TankView.SetBackdrop` swaps one; `Cmd.Backdrop` 72 / `Op.Backdrop` 47. A sculpted
  wall is surface 5 of its tank (`TankView.backDirt`, algae only) and counts as the inside of the back pane. `TankView.BackZ` = how far it sticks out: decor,
  fish, divers and the siphon stay in front of it. Setup jobs start with bare glass and bring the backdrop as a panel. Materials: `Mats.Lamplit`
  (walls) and `Mats.Bed` (floors) cap the light (`_LightMax`), or the tank lamp burns them white.
* **Terrariums** ([`docs/TERRARIUMS.md`](docs/TERRARIUMS.md)): a terrarium is an ordinary tank with `Water.Land` (`TankRt.Land`, level 0): same glass, dirt, floor, backdrop, decor, shop and
  save code. `Data/CritterDB.cs` = the animals (`FishSpecies.critter` != null; appended to `FishDB`), `Gameplay/Animals/CritterSim.cs` = how they move (server; `TerraMap` = where
  one can walk, climb, hide), `CritterView` / `Art/Animals/CritterArt.cs` = rigs and gaits, `Art/Tanks/TerraView.cs` = doors, mesh lid, lamp, `Game/World/WorldTerra.cs` = climate (`Op.Climate` 48, `Cmd.Mist` 73),
  carrier (the bucket for animals: `World.BoxFor`), droppings, `Game/JobsTerra.cs` = jobs (`JobOffer.water == Land`, `Task.Climate`), `Game/Places/TownTerra.cs` = the store Scales & Tails and `TerraSets`
  (which floors, walls and decor go with which `Biome`). Gear slots: Heater = heat lamp, Light = UV, Filter = rain (`ItemDB.LandEquip`). Items for terrariums carry `.Ld()` (`ItemDef.land`): filter
  them out of every pool meant for aquariums. Models: `BlendArt.Mesh(name)` / `BlendArt.Put(mb, name, …)` from `Resources/Terra`. New tool: `ToolId.Mister`.
* **Aquascapes** ([`docs/AQUASCAPES.md`](docs/AQUASCAPES.md)): 75 realistic pieces (`PM.S_*`, `PropArt.IsNatural`) from Blender (`Resources/Scape/*.bytes`) with their own shader (`TF_Natural`, material `NatArt.Mat`; the mesh's UV says
  which texture slice a triangle wears, > 31 = a leaf). `Game/Scapes.cs` = the 16 finished pictures (`ScapeDef`: tank, floor, wall, `parts`, `set` = signature pieces) and everything that reads them: `Snap` (building), `Complete` (reward),
  `Keep` (stone stays inside the glass; leaves are cut by the shader: `DirtSurface.Glass`), `Reachable` (dirt only where a player can see it), `For(job)` / `Dress` (jobs: `Scapes.JobBit` in `JobOffer.tasks`). `World.S_Scape` puts one into a tank. Positions are seen from the front: x right, y away.
* **Vivariums** ([`docs/VIVARIUMS.md`](docs/VIVARIUMS.md)): a terrarium with a pool: `Water.Land` **and** `TankSpec.viv` > 0 (1 pool in front, 2 at the side, 3 stream, 4 island; `spec.brack` = brackish). `TankRt.Land` = has land,
  `Viv` = has a pool too, `Dry` = a terrarium without one, `Wet` = the water in it: `t.type` stays `Water.Land`, so ask `Wet` / `Dry` before you treat `level` or `murk`. The ground is `VivShape` (`Art/Tanks/VivView.cs`; the same
  numbers in `Tools/blender/s_banks.py`): stand things on `TankView.BedY(x, z)` / `StandY`, the surface is `FloatLocal`, `PoolDeep` = the deepest spot. Pool fish: `CritterSim.StepPool`; land animals: `Critter.water` (0 stays dry, 1 walks
  through, 2 swims, 3 runs across) and `Critter.pool` (the water it needs); `FishAgent.wet` 5 swims, 6 runs on water, 7 hangs over a branch (`TerraMap.perches`). Who gets along: `Data/Community.cs`; server: `Game/World/WorldViv.cs` (pump, harmony).
  Pump = `EquipType.AirPump` with `.Ld()`; `Art/Tanks/FallView.cs` = the running water. Finished ones: `Scapes.All` with `viv` > 0 (`ScapeDef.fish` = the tenants), jobs `TerraJobs.MakeViv` (`Scapes.VivBit`, `JobOffer.Viv`).
* **Crossings, lights, car wash**: people and cars are worked out by every PC for itself (`TownView`), but the lights run on `TownView.LightClock` (server time), so everybody sees the same colour. `Gameplay/Views/TownWalk.cs`: zebra crossings made
  from the `RoadNet`, what a walker does (`Leg`: lane, to the kerb, wait, cross, to the next lane), `ZebraGap` = where cars stop for them, `WatchVan` = patient at red, honking at green, horror when the van runs a red. Car wash: `LocInfo.wash`,
  `Game/World/WorldWash.cs` (`Meta.vanDirt`, `Op.Wash` 56, tip in `FinishJob`), `TownWash.cs` (brushes), `VanMud.cs` + `TF_Mud` in `TF_ToonCommon.hlsl` (`_DirtEnabled` 3 = the van's own mud and foam). Gamepad chat wheel: `UI/Hud/HudWheel.cs` (LB + RB).
* **Fish families** (`Data/Breeding.cs` = all rules; `Game/World/WorldBreed.cs` = what the server does at night, in `NewDay`): `Breeding.Couples(world, tank)` says who, how likely, or what is missing; the tank card shows the same. Eggs = `TankRt.eggs`
  (`Clutch`, drawn by `EggView`), young fish = `FishRt.young` (days to go, scale `Breeding.Size`), `TankRt.mark == Breeding.Keep` = not for sale. Replicated with `Op.Breed` (57).
  **A colour is a species of its own by id**: `base + morph * 1000`, made by `FishDB.Get(id)` when first asked for (`FishSpecies.Root` = the plain one, never in `FishDB.All`), painted by `MorphArt` from the plain fish's picture. Species with `bred` (hybrids) must stay out of every
  shop, job and random pick. **New species and critters go after `Breeding.AddAll()`** (saves store ids by position). Fishdex: `Meta.morphs` (bits per species), `DexGoals` (rewards, `Cmd.DexClaim` 84), page in `UI/Phone/PhoneDex.cs`.
* **Terrarium families** (`Data/Nests.cs` = all rules; `Game/World/WorldNest.cs` = server, called from `BreedNight`): a coat is a species of its own, a family = everybody with the same `latin` (`Nests.Wild` / `Kin` / `Match`), hybrids = `Nests.Mixed`. A nest is a prop (`PM.EggNest`, content = up to four kids packed in 7 bits each,
  count = how many), the incubator too (`Hatchery` packs eggs, progress and dial into content + count), so `Op.PropContent` replicates and the save keeps them. `Cmd.Nest` 86. Views: `NestView.cs`; hands: `ToolsNest.cs`. A box with young ones carries their days in `dirtSeed` (`World.YoungIn`).
* **Shy customers** (`Game/World/WorldShy.cs`, `Shy` in `Nests.cs`): one at a time (`World.shy`), beside the ordinary `shoppers`. `Cmd.Pet` 85 is sent again and again while [E] is down; the server does trust, nerves and tension, `Op.Shy` 58 carries them, `UI/Hud/HudShy.cs` shows them, `ShyPose` moves the customer.
* **Clock, light, weather**: `Game/Sky/DayTime.cs` works everything out from `Meta.hours` (`World.TickClock` on every PC, the server's every 10 s with `Op.Clock` 55): `Dark`, `Rain`, `Fog`, `Clouds`, `Grip`, the key colours per hour, `SpellSky`. `Apply()` hands it to
  `Resources/Shaders/TF_Outdoor.hlsl`, which every world shader includes. **`TF_Outside(ws, N)` decides per pixel**: in a room (`RoomMap`, built from all `RoomWalls`) the light stays as `Boot.SetLighting` set it, outside it follows the clock. Title screen and night jobs: `DayTime.Running` is false,
  all of it is neutral. `SkyView` = rain, lamp glow and the 12 lights nearest to the camera (`LocInfo.lamps`, headlights); `TownSky.cs` = umbrellas. Lit only after dark: vertex colour `Mats.NightGlow(c)` (alpha 131), window panes `Mats.Pane`. Tests: `DayTime.ForceHour` / `ForceSky`.
  A mesh with endless bounds is drawn by the interface camera as well (over everything): keep bounds small and move it with `PlayerController.Cam`.
* **Dream tanks and twists**: `Game/Wishes.cs` = themes, texts, who gets what (`Dress`, from the job's own seed) and all the money; `Game/World/WorldWish.cs` = the server's side (order, `StyleScore`, `StartTwist`, `WishTick`, `WishPay`);
  `UI/Hud/HudWish.cs` = the two gold rows. `JobOffer.wish / twist` are written at the END of `Meta` (`WriteWishes`), not in `JobOffer.Write`. Both only add money (a dead VIP is the exception).
* **Sick animals** ([`docs/VET.md`](docs/VET.md)): `Data/Ailments.cs` = the six illnesses (who, remedy, cause), `Game/JobsVet.cs` = the offers (`VetJobs.Levels` 8 / 9 / 10), `Game/World/WorldVet.cs` = patients (`FishRt.ill / examined / dosed / cure`),
  `CauseGone`, the case (`Cmd.Vet` 77, `Op.Vet` 53; the case's `count`: bit 0 open, bit n = remedy n is out), `ToolsVet.cs` = the player's side, `SymptomArt.cs` = patches sewn onto the animal's own mesh, `VetCaseView.cs` = lid and bottles
  (`Spots` = the same numbers as in `p_vet.py`). A remedy alone stops at 60 % (`World.DoseOnly`). Water that made somebody ill is `Stale`: no filter and no plant clears it. PlayFx kind 11 = a remedy.
* **Voice chat** ([`docs/VOICE.md`](docs/VOICE.md)): `Core/VoiceChat/`: `VoiceChat` (microphone, talk key, what goes out, who is heard how loud), `VoiceClean` (noise, level, limiter), `VoiceCodec` + `VoiceTables` (own 48 kHz codec: changing it = a new
  `NetBoot.Version`), `VoiceOut` (one per other player), sent with `NetPlayer.VoiceRpc`. The owner wants it **clean: no radio effect, no beeps, no pitch gags**. Tests never open the real microphone (`VoiceChat.FakeMic`). UI: `Menus/MenuVoice.cs`, `Hud/HudVoice.cs`, `CrewVoice` in the Crew app.
  `VoiceChat.Duck` turns the music down. (`Core/Voice.cs` is something else: the made-up language of the townspeople. `Tests/SynthVoice.cs` = the made-up speaker of the tests.)
* **What isn't drawn** (`Core/Sight.cs`): right before the world camera draws, everything of the town, the walkers, cars and tanks is checked: behind a wall (`RoomWalls`, made by `EnvArt.Room`: walls with their openings), not to be seen
  through any door or window of the room you are in, or only a few dots big → `Renderer.forceRenderingOff` / `ShadowsOnly`. Never use these two on such renderers for anything else. A new hole in a wall must be in `openings` / `windows` of `Room(...)`,
  or what is behind it disappears. Bushes and undergrowth of the town go into `Plot(p)` / `Plot(p).low` (`Greens`): cells with a coarse copy for far away (component `Detail`: which of the two, and from what size on). Things added to the town after it was built are always drawn (`Sight.Learn` runs once); new moving things: `Sight.Add`. A wall without a `Room` hides nothing. `Sight.On = false` = everything is drawn.
* **Joined scenery** (`Game/Places/Bundle.cs`): what stands in the job houses you only see from outside, and the hedges, is merged per room and material after it was built (what is in a room is only drawn from within about 65 m); anything with a script, a property block or glass stays by itself. So nothing may look
  for a single piece of furniture of a scenery site later.
* **Quality levels** are set in `Options.ApplyDisplay` (world size, edge smoothing, shadows, `InkFeature.Shade` = corner shade; its settings come from the post volume since URP 17.7, not from the renderer feature). `Art/Kit/Ink.cs` takes the place of the
  asset's "TF Outline" while the game runs (passes 1 and 2 of `TF_Outline.shader`; pass 0 is the old way, still used in the editor's scene view): change the line's maths in both.
* **The town is kept between trips** (`Game/Places/TownKeep.cs`): `BuildTown` (Town.cs, in small steps with `yield return`) runs once, behind the title
  screen (`Locations.Warm`) or on the first load, under its own root "Town". `Town(root, info)` then only moves it under the new location, hides
  the active job's lot, and switches stations and lights off at a job (`Interact.enabled`, so check that when you look for an `Interact`).
  Anything in the town that depends on the save game must be set there (like the sign with the shop's name), and nothing may
  change or destroy its objects during play. `Folk` keeps the walkers and shopkeepers. After a trip `World.Tidy` frees unused meshes.
* **Night fishing** (`Gameplay/Player/Fishing.cs`, a part of `NightView`): the minigame runs on the angler's screen; `Cmd.FishLine` 91 → `Op.Night` 6 shows
  the line to the others, `Cmd.Poach` {spot, tier, quality} asks for the catch → `Op.Night` 7 (the leap). `World.OnLake` keeps boats off shore and islands.
* **Pictures** (`Art/Places/PictureArt.cs`, [`Tools/art`](Tools/art/README.md)): 65 paintings, posters, signs and rugs share one sheet (`Resources/Art/Pictures.jpg`, one material `PictureArt.Mat`): `Picture(name, height, Frame.X)`, `Rug(name, width)`,
  `Size(name, height)`. They are painted by scripts from the game's own models: never download one. **Who hangs what where:** `Game/Places/Dress.cs`, one method per place (`Pic`, `On`, `Stand`, `Ceil`; walls front +z, back −z, left −x, right +x); it runs
  after the place's builder and draws no number from the shared seed. Bedrooms, bathrooms and kitchens take theirs from `WingLook` (`bedPic`, `bedDoor`, …).
* **Shop decoration** (`Data/RoomItems.cs` = catalogue, prices, charm, starter set; `Game/World/WorldRoom.cs` = where something may hang or stand, server and ghost ask the same `RoomBlock`; `Gameplay/Tools/ToolsRoom.cs` = the player's side;
  `Gameplay/Views/RoomView.cs` = what moves, sings or can be played with; models `Tools/blender/q_decor.py`). A piece is an ordinary prop: `count` 1 = it is up, 0 = small in the hands or on the floor. `Cmd.Room` 78 (0 put up, 1 take down, 2 play), PlayFx kind 12.
  `RoomItems.Charm()` brings customers sooner (`Pull`, full at `FullCharm`). `LocInfo.wallKeep` = walls that must stay free (signs, switches): add new wall fixtures of the shop there. `World.FirstDecor` puts the starter set up once per save (`Meta.decorated`).
* **Shop looks** (`Game/ShopLook.cs` catalogue, `Art/Kit/LookTex.cs` patterns, `Meta.look / lookOwned`, `Cmd.Look` 71): four parts
  (shop wall, shop floor, back wall, back floor); `ShopLooks.Refresh` repaints the built rooms on every peer. New looks go at the
  END of their part's list (saved by position).
* **Trophies** (`Game/Trophies.cs`): derived from `Meta` (+ `Meta.stats`, bumped on the server with `S_Stat(Stat.X)`);
  new `Stat` values go at the END of the enum (saved by position).
* **Gamepad:** `In` maps pad buttons onto keys (`In.Pad`), `In.Prompt` renames "[E]" etc. while the pad is in use,
  `UI/Kit/PadCursor.cs` moves the cursor in menus / phone and plays rumble (`PadCursor.Rumble`, fed by `CamShake.Add`).
* **Gameplay:** `In.cs` (input helpers: `In.Down(Key.X)`, `In.LMB`, `In.Blocked` when UI is open), `PlayerController.cs`,
  `PlayerTools.cs` (aiming, prompts, one frame of whatever is in hand) with one `Tools….cs` per tool or station, `ViewModel.cs`,
  `DirtSurface` (3D dirt texture per surface; IDs `1000 + tank*8 + pane` for glass (4 = the floor, 5 = the back wall), `1000000 + propId` for props).
  * **Hand mode:** while LMB holds a contact tool / the net, `PlayerController.LookFilter` hands the mouse delta
    to `PlayerTools` (`handOff`) so the mouse moves the tool, not the camera. `HandDir` is the aim ray.
  * **World tools** (`WorldTool.cs`): sponge / brush / vac / net / siphon hook / food tin are posed *on the surface*
    (`PoseSurface`, `PosePole`, `PoseInner`, `PoseTail`) and the local arm reaches from `Shoulder(cam)` to the grip
    (`PoseArm`). Remote players get the same rig from `NetPlayer.UpdateRemoteWorldTool` (AimPoint +
    `toolEngaged` flag bit 16). Contact-tool art convention (`GearArt`): origin = contact point, +z into the
    surface, +y up the handle.
  * **Tool looks and effects:** `Art/Tools/ToolKit.cs` has the shared parts (`Loft`, `Soft`, `Handle`, `ClearTube`, `Accent(tier)`); `GearArt`
    builds the tools once for the world and `ToolArt` places the same parts in the hand. See-through parts go into a second
    `MB clear` drawn with `Mats.Clear` (world, before the tank's water) or `Mats.ClearVm` (in the hand). `Gameplay/Tools/ToolFx.cs`
    `Work(...)` = what a contact tool does per frame, `Impact` = where a jet lands; `Jet.Set(from, bend, to, …)` every frame it runs.
    Call them for the local tool **and** in `NetPlayer.UpdateRemoteWorldTool / UpdateRemoteFx`, so co-op players see the same.
  * **Water trailer hoses** (`Hoses.cs`): `Cmd.HoseGrab/HoseDrop` (40/41) set `World.hoseHolder[i]` via `Op.Hose` (31).
    Every peer traces the hose itself from the holder's position (floor crumbs + string-pulling) and the holder is
    leashed with `PlayerController.SetLeash`. While carrying, `np.tool = 20 + idx` and the viewmodel is the nozzle
    gun `(ToolId)20/21`. The server only accepts a positive `Cmd.Water` from the holder of the matching hose.
  * **Shrink ray / tiny divers** (`Game/World/WorldTiny.cs`, `Gameplay/Tools/ToolsShrink.cs`): `World.tiny[id]` = TinyRt state
    (1 floor, 2 carried by `holder`, 3 swimming in `tank`), set only by the server (`Cmd.Tiny` 62 sub-actions, `Op.Tiny` 40).
    Every peer scales the body (`NetPlayer.scale`, log-space animation) and places carried players at
    `NetPlayer.HoldPoint(holder)`; the tiny owner runs `PlayerController.Swim` (cc off, clamped inside the glass) and
    `PlayerTools.TinyUpdate` instead of tools. Snails / crust = `World.growths` (`GrowthRt`, `Op.Growth` 41: 0 spawn, 1 size,
    2 remove), drawn by `GrowthView` (no colliders: picked by a ray-sphere test). `Fx.Scale` shrinks particle bursts.
    In a tank the diver keeps `TinyToolOk` tools (`TinyStats` per tool). `Art/Tanks/Underwater.cs` adds a
    `FullScreenPassRendererFeature` (TF_Underwater shader) to the renderer **at runtime** and enables it only while the
    local player is under water; it gets the tank's world→local matrix and water box as `_UW_*` globals.
  * **Drivable decor** (`Game/World/WorldRide.cs`, `Gameplay/Player/Rides.cs`): a tiny diver boards decor whose `Rides.KindOf(PropRt)`
    is not None (model in `KindOf(PM)`: Ground car, Fly sub / UFO, Float boats / duck / tub; collider radius 4.5–25 cm)
    with `Cmd.Tiny` sub 9 (a = prop id); 10 gets out (+ `V pos`, `Q rot`: the parked pose), 11 honks (PlayFx kind 10,
    PM in `d.x`). The server only keeps `World.rides` (player → prop, `Op.Ride` 44, in the tiny snapshot) and ends a ride
    in `S_Tiny` when the rider leaves the tank. The rider's client simulates in tank-local space and places the prop
    every frame (`seatW − frame*seat`); peers place it from the rider's position and `holdYaw`. A Float vehicle parked
    on the surface has `count` 1 and `Rides.Afloat` keeps it on the water level; picking it up resets it.
  * **Chests** (`Gameplay/Views/ChestView.cs`, `PropArt.ChestBody/ChestLid/ChestHinge`): the lid is a child mesh (the body
    keeps the full model's bounds, so collider and dirt map are unchanged). `count` 0 = ajar (as bought), 1 open,
    2 shut; `Cmd.Chest` (65) toggles it (full size: [F] within 3.2 m; tiny diver in the same tank: [E] within 0.3 m).
  * **Water on the floor** (`Game/World/WorldWater.cs`, `PuddleView`, `ToolsMop`, `BagView`): a bucket's `count` = percent
    full, `content` = water type; `Cmd.Bucket` (63) scoops / pours, `Cmd.Mop` (64) wipes. Puddles are server state
    (`Op.Puddle` 43, root-local). Thrown buckets spill, thrown fish bags burst, overfull tanks overflow.
  * **Moving tanks** (`Game/World/WorldMove.cs`, `Gameplay/Tools/ToolsMove.cs`): [Hold F] on a display tank shows a ghost snapped to
    `World.Grid` (25 cm); `Cmd.PlaceTank` (32: id, pos, yaw) → server check → `Op.TankMove` (42). Floor drops snap to
    the grid too ([V]).
  * **Loading zone:** `LocInfo.hasLoadZone / loadZone / loadZoneYaw` (jobs 1–13, found on the built level). Job
    deliveries and van cargo land there.
  * **Balance:** cleaning tasks are done at `Jobs.CleanDone` (0.8); all of them at `Jobs.Spotless` (0.97) pays the
    spotless bonus (`World.JobSpotless`). Pond gear has `ItemDef.pond` (`.Pd()`): ponds take only pond gear.
    Unreachable dirt cells (behind pond steps) are cleared with `DirtSurface.MaskOut`.
  * **Pandazole decor (optional):** `Scripts/Editor/TFPandazole.cs` bakes prefabs of a locally imported Asset Store
    pack into `Resources/Pandazole/<PM>.asset` meshes, fitted to the procedural model's bounds; `PropArt.Get` prefers
    them. Both the pack and the baked meshes are git-ignored (EULA): never commit them.
  * **Asset Store packs (optional):** `Scripts/Editor/TFPackArt.cs` bakes the Vehicle Toon Pack, the Pandazole nature
    models and an ocean pack into vertex-coloured meshes under `Resources/PackArt/` (git-ignored). `Art/Kit/PackArt.cs`
    loads them (`Get`, `Family`, `Pick`), `Art/Places/NatureArt.cs`
    has the hand-picked tree / bush / grass / flower sets. Every caller keeps a procedural fallback.
  * **Terrarium by hand** (`ToolId.Glove`, `Gameplay/Tools/ToolsTerra.cs`): the glove takes one animal at a time (no net in terrariums), [R] front doors, the thermostat dial (`TankRt.dial`), sweeping the floor out (`Gameplay/Views/PanView.cs`),
    shrunk in a terrarium you walk (`Gameplay/Player/Stroll.cs`) and hungry animals hunt you (`Game/World/WorldSnack.cs`, server); a bite = `HurtView` (the arm is off for a while).
  * **Voices** (`Core/Voice.cs`): everybody speaks a made-up language, **recorded** (the owner found the old synthesizer robotic): `Resources/Talk/<name>.ogg` + `talk.txt` (where each sentence starts, its mood, its lips), one bank per person or a
    few passers-by together, made by `python Tools/voice/people.py [names]` with a speech model that is not in the repo (its header says where it comes from). `Voice.Pick` takes a sentence of the right mood and never the same twice.
  * **What they say** (`UI/Hud/SpeechLabels.cs`): drawn on the screen, right above the head, never outside the picture; a speaker behind you or out of sight = at the edge, with the name. It keeps off `HUD.Taken`: add new HUD panels at the top there.
  * **Tubes and cables** (`Art/Tanks/TankLines.cs`, `TankLinesPower.cs`, `TankLinesWet.cs`): one mesh per tank, made new when what is installed changes (`Sign()`), without a collider, on every peer for itself. A new filter, pump, lamp or heater
    needs a line in `TankGear()` (where its cable or tap is), and its model no loose stub of its own. Outside filters look for free floor (`FloorSpot`), plugs for a wall (`RoomWalls`), else a socket in the floor.
  * **Where fish can swim** (`Gameplay/Animals/FishMap.cs`): a grid of free water per tank, made from the real meshes of ground, wall and decor (`MeshRay.Faces`), hollow rocks count as solid; made new when something in the tank changes. `FishSim.KeepOut`
    slides a fish round things and brings one out that had something put on top of it. **`Art/Tanks/BedShape.cs`** = one closed body for every floor, down to the bottom pane in any tank shape.
  * **Snails** (`Gameplay/Tools/ToolsSnail.cs`, `Art/Tanks/SnailView.cs`): hold and rock the mouse; the mouse goes to the snail meanwhile (`PlayerTools.FilterLook`). **Siphon** (`Gameplay/Tools/SiphonFx.cs`): the water in the hose is state (`Fill`, `Gulp`), the same for the
    local tool and for co-op viewers (`NetPlayer.SiphonSeen`).
  * **Open / closed** (`Gameplay/Views/ShopSign.cs`, `Meta.closed`, `World.FlipSign`): anything new that brings customers or sells by itself must ask `Meta.I.closed`.
  * **Cars** (`Art/Places/CarArt.cs`, `Tools/blender/t_cars.py`): four bodies whose magenta and cyan are swapped for the paint, wheels apart, extras on the roof by style and colour (no die: the shared seed must not move). The pack's cars are no longer used.
  * **Pickaxe** (`Gameplay/Tools/PickSwing.cs`). **Prices** (`PropRt.mark`, `Workshop.Willing`, `Cmd.Price`).
  * **Carrying** (`Gameplay/Player/Carry.cs`): every held prop gets a `CarryStyle` (Two hands on its sides, a Handle fist,
    or the Palm under it) from its measured shape (`Carry.Of`, cached per prop: bounds, handle point for bucket / case /
    sacks / fish bag, the palm support spot and side grips found by `MeshRay` on the real mesh). `NetPlayer.HoldPoint`
    → `Carry.FirstPerson` (owner, in view) or `Carry.ThirdPerson` (everyone else: from the rig's shoulders). First
    person, `ViewModel.UpdateCarry` poses two world-layer `ArmRig`s onto the prop's *actual* transform (it trails the
    hold pose, the hands stay on it); remote rigs aim their straight arms with `Carry.ArmRot` (`CharRig.armOverrideL`,
    `palmR/L`, `fistR` markers). Handle items swing (`Carry.Swing`). `Carry.ShowSelf` (tests) shows your own carry.
  * **High five** (`Gameplay/Player/HighFive.cs`): [H] = `np.emote` 3 (hand up). A player whose hand is up and who sees another one up near by sends `Cmd.HighFive`; the server answers with one `Op.HighFive` 49 (both may ask), and every
    peer runs the same clap on both bodies (`NetPlayer.fiveT` seconds, `fiveUp` 0..1, `fiveLeft` = the right hand is busy). `HighFive.Point` = where the palms meet; `Arm` turns and stretches the rig's straight arm
    there (after everything else in `CharRig.LateUpdate`, `rig.owner` = the player), `ViewModel.UpdateFive` your own; `PlayerController.FiveStep / FiveLook` move and turn you. `HighFive.Hold` freezes it for a picture.
  * **Net minigame:** `NetUpdate` dips the hoop into the tank (`np.NetInWorld`, `worldNetBag`), the client sends
    `Cmd.NetCatch` (39) per fish and the server validates distance to the hoop.
* **Art:** `MB` mesh builder (transform stack, primitives, rounded boxes), `Mats` (material cache, `Toon`,
  `Vertex`), `Tex` (procedural textures), `FishArt`, `PropArt`, `EnvArt`, `HouseArt` (building exteriors from an `ExtStyle`, yard props, neighbour houses, hedges), `VanArt` (the shop van),
  `CharArt` (builds a figure from a `CharLook`, names / colours of the 12 players; `CharRig` = what the game sets on it: speed, emote, expr, react, lookAt),
  `Crowd` / `NpcArt` / `NpcMotion` (everybody who isn't a player: `Crowd.cs` = the list, `cast` 1–27 with a name (= `look` in jobs, keepers and the net) and 52 passers-by put together from pieces;
  `NpcArt` turns the Blender models `N_*` into one skinned mesh, paints it (a vertex's uv.x = its slot in `Slots`) and gives it eyes and mouths; `NpcMotion.Step` = walk, knees, elbows, hands (`Reach…`), habits and idle
  gestures). A new person = a function in `Tools/blender/n_*.py`, a row in `Crowd.cs`; look at it with `chars -tf_what cast`. Customers get theirs from `Crowd.Pick(name, id)`: same on every PC),
  `HeroArt` / `Heroes` / `HeroesStreet` / `HeroRig` (the 12 player characters: `CharLook.hero` picks a builder, 0-7 in `Heroes.cs`, 8-11 in `HeroesStreet.cs`; `HeroArt` has the
  kit: `Body` lofts with colour `Band`s, `Soft`, `Curve`, `Decal`, `Skull`, `Eyes`, `Faces`; `HeroRig` has spring bones, the
  living face, bubbles and the bowl pilot). A new character = a builder, a row in `CharArt` (name, blurb, colour, look), `PlayerCount`,
  a `case` in `HeroArt.Build`, and a `CrewSpot` in `Menus` (the title is a crew photo: `Seated` sit in front, only `Standing` ones wave).
  A beak or a jaw is `Face.own` (built per expression),
  `BodyArt` (`CharLook`, expressions, five-finger `Hand` and `GripHand` around
  a pole), `ToolArt` (viewmodels), `GearArt` (world tools, water trailer, nozzles), `TankView`, `Fx` (particles).
  `MB.Clear()` + `MB.Fill(mesh)` rebuild a mesh in place (the hose tube is rebuilt every frame).
* **UI** (`UI/`), the look is "wet and inked": `Skin` = the kit everything is built from: `Glass` (dark tank glass, HUD), `PaperCard`,
  `Window` (a menu window = an aquarium: hood with the title, lamp, water, weeds, gravel; returns the space inside), `Bubble` (round icon),
  `Flat` (**every button: one colour, thin edge, no gloss, no wobble; the owner found glossy candy buttons childish**), `Candy` / `Frame` (faces and ink edges for
  HUD parts and plain images), `LiquidBar` (every bar), `WaterSlider`, `ToggleSwitch`, `Chip` (a pill as wide
  as its text), `KeyText` (**draws `[E]`, `[Hold LMB]`, `[Q/R]` as key caps, mouse and pad buttons: use it for every text with keys**), `WaveSheet` (moving
  water, the travel curtain and the title), `PopIn`, `Sway`, `Burst`. `Glyphs` / `IconPainter` = SDF-drawn icons by name (`IconPainter.Glyph("net")`,
  `TaskGlyph(task)`). `UIKit` = nodes, text, `Button(…, glyph)`, `At`, `Fill`, `Size`. `HUD` = overlay (one `game` root; messages stack on the left under
  the phone chip, the song card sits small at the bottom left and lifts the chat; popups with five ★/☆ in their text show them as big stars, text colours are darkened for
  paper by `OnPaper`), `Phone` (apps enum: Home, Jobs, AquaMart, FishMart, Dex, Messages, Bank, Shop, Crew, Perks, FishBay, Night, Trophies, Radio = a widget on
  the home screen; `Card`, `Tile`, `Tab`, `IconTab`, `K` are its parts), `MenuList` (title and pause menu: words + one gliding slab), `Menus` (title, slots, character select, join, options, pause; `Win` = a window that fits
  every UI scale), `Icons` (3D → RenderTexture icons). Colours in UI art: `Skin.H("rrggbb")`.
  Canvas reference resolution 1920×1080 (`ScaleWithScreenSize`, match 0.5) scaled by `Options.UiScale`.

## Recipes
* **New fish:** add an `N(...)` line in `FishDB`. Appearance is derived from name / flavour / rarity in `FishArt`
  (check it with `-tf_test fish`).
* **New item / decor / equipment:** add to `ItemDB` (+ a `PM` model and a builder in `PropArt`). AquaMart lists it automatically by category.
* **New room decoration:** a function in `q_decor.py` (or a picture, see `Tools/art/README.md`), a `PM` at the end of the enum, a line at the very END of `RoomItems.Fill` (whatever page it is on: saves store item ids by position). As long as
  `ItemDB.Rooms()` is the last method in `ItemDB`'s constructor, that is the end of all items; after somebody added another method behind it, new pieces need a method of their own after that one.
* **New command:** add a `Cmd` const (unique byte), a `case` in `World.HandleOne` that calls your `On…` method in `WorldCommands.cs` (or in the file of
  your mechanic; validate everything, since clients may lie), and send it with `NetGame.I.Cmd(new W().B(Cmd.X)…ToArray())`.
* **New replicated state:** add an `Op` const, write it on the server with `E(Op.X)…; Commit();`, read it in
  an `Apply…` method called from `World.Apply` (`WorldApply.cs`), and include it in the snapshot writer if it's persistent.
* **New location:** a `LocDef` in `Defs` + a builder `case` in `Locations.Build` + tank slots / stations in `LocInfo`.
* **New phone app:** extend `Phone.App` and add a page builder plus a home icon.

## Pitfalls already hit (don't repeat)
* `MB.Push` with a negative scale mirrors a part and turns its triangles inside out (left hands looked like skeletons):
  remember `mb.TriCount` before it and call `mb.FlipFrom(start)` after it.
* Two faces in one plane flicker. `MB.ToMesh` lifts coplanar faces of one mesh apart (`NoFights`; `MB.keepFlush` turns it off),
  between objects give the big backdrop a higher rank with `Mats.Behind(material, rank)` (walls 4+, floors 20, lawns 24, land
  28). Never use the hardware `Offset`: the lawn came through the shop floor. Check with `-tf_test zfight`.
* Thin steps and slivers (stacked mouldings) give dashed ink lines: use one board with a sloped lip (`EnvArt.Room`, `Slope`).
* The outline inks every small bump and thin edge black: build characters from few, big, soft shapes. A two-colour part needs two
  shells (colours blend across a triangle when set per vertex).
* `TF_OUT` must be an absolute path, or a test writes no screenshots.
* Growths, tools and divers that must respect a sculpted back wall hit `TankView.WallFilter` (its mesh); the tank's own colliders don't know it.
* Never create Unity objects (`MaterialPropertyBlock`, `Material`, `Mesh`, `Texture2D`, …) in a MonoBehaviour's field
  initializer: the editor throws and leaves the rest of the fields null, a built game doesn't. The `Tools/run.sh` tests only
  run the built game, so press Play in the editor (or in a second clone) after touching fields of `World` and friends.
* The net prefabs need their `GlobalObjectIdHash` in the file (0 = nobody spawns, but only in an editor started with a warm
  Library): `NetPrefabs.EnsureHashes` writes it. Test editor changes with **two editor starts**, not just one.
* Play must reload the scripts (`TFPlayModeReload` in `TFSetup.cs`): the static caches don't survive a second Play.
* A renderer's materials array must not be longer than the mesh's submesh count (the extra material redraws the last
  submesh). Build the array from `mesh.subMeshCount`.
* Stair ramps are on PlayerBlock: only players collide with them. Aim rays, thrown props and fish pass
  through, so don't rely on them to hold props.
* Put things on the terrain with `Locations.LandY` (the mesh's own triangle height); `LandH` differs between lattice points
  and things float or sink. The hill is walled by 120 m PlayerBlock walls: keep the walkable slope under ~30°.
* Filling a tank needs the trailer hose: tests must `GrabHose(idx)` (TestBot) before `Cmd.Water` with a positive delta.
* Carrying a trailer hose locks tool switching and blocks `Hold`; drop it (`Cmd.HoseDrop`) before picking things up.
* TMP in this version: use `textWrappingMode = TextWrappingModes.NoWrap/Normal` (`enableWordWrapping` is gone).
* Key names in player-facing text go in brackets (`[E]`, `[Hold LMB]`, `[TAB]`) so `In.Prompt` can rename them for a
  gamepad; toasts and tool hints pass through it. `GameRoot.Awake` forces the invariant culture ("$4,321" on a German PC too).
* Two tests at once fight over the log file and the game port, and load the PC: one after the other (`Tools/seq.sh`).
* `Graphics.Blit` leaves its target active: put `RenderTexture.active` back afterwards, or the next screen clear wipes that texture (an empty hotbar slot).
* A shader error can be stale: Unity caches the failed compile ("out of memory" too) and repeats it in every later build until the shader's code really changes (a comment is not always enough).
* Tools and rays go through the leaves of the big `S_…` pieces (`MeshRay.Solid` = the wood and stone). Anything a player has to reach there must be measured on `Solid`, or it can't be cleaned (`-tf_test cleanfeel`: REACH OK).
* Pieces of a scape and other leaf models are full of crossing faces on purpose: `ZFight` skips them, `NoFights` never sees them (they come from files).
* `WaitForEndOfFrame` never returns without a window: take pictures with `Boot.Shot` only.
* The `pad` test swaps in a virtual mouse and keyboard; never warp or drive the real cursor in a test (someone may be using the PC).
* Anything drawn with `Graphics.Render…` must be issued in `RenderPipelineManager.beginCameraRendering`, or pictures without a window don't have it.
* An NPC steps aside for players and then walks back to its `goal`: if a player stands ON the goal it used to circle for ever (`Npc.SpotTaken` stops that).
  An NPC that has to hold still for something gets a new goal where it stands (`World.MakeRoom`).
* Never use `??` or `?.` on UnityEngine.Object (destroyed objects aren't null). Use explicit `!= null`.
* Toon shader: specular only from the main light and only on curved surfaces (flat floors got hard blobs).
* Viewmodels must be destroyed with `PlayerTools` (or they float over the title screen).
* Toasts are de-duplicated (same text within 4 s refreshes the existing one).
* `Menus.TogglePause` creates `Menus` if needed. `Menus.Create()` runs in `GameRoot.Awake` (autosave depends on `Session.Tick`).
* Segoe UI fonts are copied locally by `TFSetup.EnsureFonts` and are git-ignored (licence). Never commit them.
* Equipment must be installed via `Cmd.Install` (`Cmd.Place` refuses equipment). One per slot per tank.
* A player can hold only one prop: a failed `Install`/`Place` leaves it in hand and blocks the next `Hold`.
* Two cleanliness metrics: `DirtSurface.Clean01/LayerClean01` are **relative to the starting dirt** (job task
  progress). `LayerAbsClean01` / `TankView.AvgGlassAbsClean` are **absolute** (display, shop sales, saves).
* Shop save format is versioned (`ShopFormat` in `WorldSave.cs`; first int negative = version). Bump it and
  keep reading old versions when you change `SaveShop`/`LoadShop`.
* A remote player's `transform` may be moved by a van seat or a carrier's hand. Anything that should follow where they really
  are (the van follows its driver) reads `NetPlayer.NetPos`, or the two hold each other in place (`Tools/lan.sh`: VAN SYNC).
* A lot that is driven into needs an entry in `TownStreets.WaysIn()`: there the kerb is lowered and the paving runs through the sidewalk. Its own
  paving has to reach the sidewalk (5.3 m from the middle of the street), or a strip of lawn stays between. Road paint on a street that climbs
  is laid with `Ribbon` / `Junctions.Paint`, never as a flat box (it floats or sinks). Check with `-tf_test roads`.
* The van drives forwards out of its spot in a curve and needs the way out up to 9 m AHEAD of where it stands: a job's driveway (`SiteDrive`) lies 6 m in front
  of `info.van`, not beside it. A fence, tree or bench there locks the van in: `-tf_test plots -tf_what drive`.
* A test that goes from job to job uses `GoTo(loc)` (there is no way straight from one job to the next) and checks `World.I.locId` afterwards, or it looks at
  the same place every time and says OK.
* Town colliders: the van's box test hits everything on Default / Glass / Interact / PlayerBlock. Keep the driveway in
  front of the shop (x −14…8, z 8…13) free of solids, or the van can't swing out (a sign and a lamp there blocked it).
* A packed custom tank (`ItemDB.PackSpec` v3) is a NEGATIVE number: test it with `!= -1`, never with `>= 0`. The format is full: a 26th backdrop or a
  9th shape needs a new one. Terrariums have a format of their own (v4: positive, bit 29 set, bit 30 clear; `ItemDB.IsLandSpec`), sizes in 10 cm steps; vivariums another (v5: bit 28 set, 29 and 30 clear).
* `spec.substrate & 63` = the floor, bit 64 = the floor is out. A display tank in a store that isn't part of the world has its own `TankRt` with `local` props (`LocalTank`).
* A model with thousands of faces (a floor or backdrop sample) needs `mb.keepFlush = true`, or `NoFights` compares them all for minutes. A `while` loop
  that walks along a wall must step past an edge (`+ 0.001f`), not onto it: float rounding once hung the game in the temple wall.
* Older specs (`ItemDB.PackSpec`) use bit 30 as the v2 flag: index arrays with an unsigned modulo
  (`(uint)packed % n`), never `packed * k`. The tank shape rides in the high nibble of the spec's frame byte
  (`World.WriteSpec`), so old saves read as shape 0.
* Automated tests ignore real Esc / pad Start (except `pad`): someone using the PC must not pause a test run.
* Empty hands stop at the glass (looking at a tank = feed / move it). Whatever a player must take out of a tank needs a way through (`PlayerTools.JunkNear`), and a test that aims and presses [E]: a `Cmd.Hold` from a test works on everything.
* Glass and water are transparent with ZWrite Off: anything inside a tank is only seen through them, so keep backdrops and
  rock walls high-contrast and clean water clear, or they vanish into the haze.
* Shrunk players have their capsule collider switched off (a carried friend in front of the camera ate the aim ray at the
  tank). Pick tiny players with `PlayerTools.PlayerOnRay`, not physics.
* Never add renderer features by editing `PC_Renderer.asset` for runtime-only effects: batch builds rewrite the Settings
  assets and they are not committed. Add the feature in code (see `Underwater.AddFeature`) and remove it in `OnDestroy`.
* A mesh that replaces a procedural prop model must keep its exact bounds (box collider and the prop's 3D dirt map are
  built from them; peers without the replacement must stay in sync).
* `ToolId` values are not saved (tools are derived from upgrades), so `Shrink` could go before `Count`; `ToolNames` /
  `ToolHints` are indexed by it.
* Anything placed from a location's shared seed (trees, flower beds, lawns, parked cars) must draw the **same** numbers
  with or without the asset packs: take one `rng.Next()` and work from a private `System.Random`, or co-op peers
  without the packs get a different town (houses, colliders).
* Trees from `EnvArt.Obj` with `collider = true` got a box round the whole crown; use `Locations.TreeObj` (trunk only).
* Job builders run twice per load in town mode (scenery and live): anything with a global side effect (lighting,
  statics, `info` fields of the live location) must be skipped while `Scenic`; builders get a dummy `LocInfo` then.
  New outdoor extras of a job (beyond its lot) need a `lotClip` check, or they land in the street / the neighbours.
* A trip fades the screen for 0.6 s before the world is swapped (`World.BeginTrip`, also from the phone and the van's [E]): tests wait ≥ 2.5 s after a travel / arrival.
* Builders place everything with `localPosition` / `localRotation`, never world `position`: rooms are built under
  offset, rotated roots (job houses stand all over the town). World-space window panes once piled up in the shop.
* Only one FL Studio runs at a time, and a second start hangs on a dialog: `Tools/music/make.py` renders one song after the other, and
  FL Studio must be closed before. A project must be in song mode, or only its first pattern is rendered.
* Music that has to keep time uses `Radio.Pos` (real time), never `Time.time`: loading a town stops the frames, not the song.
* Sfx loops: 0 scrub, 1 hose, 2 washer, 3 vac, 4 net swish, 5 engine, 6 siren, 7 toy motor (rides), 8 the van's engine howling (revving). A new loop goes at the
  end of `loopClips` in `Sfx.Init`.
* A Float vehicle's `count` means "afloat", a chest's `count` its lid: don't reuse `count` for anything else on decor.
* **New items go at the END of `ItemDB`'s constructor** (and new `PM` values at the end of the enum): saves store
  item ids by position. Inserting in the middle shifts every later id. The end is a new method called LAST in the constructor (after `Rooms()`), not the end of `Terra()` or `Vivs()`:
  five items added there once would have turned every aquascape piece of an old save into another one.

## Git
* Remote: `origin` → GitHub `Teacan/TankFlippers` (public). Branch `main`.
* Never commit `Library/`, `Build/`, `Logs/`, `UserSettings/`, `Tools/out/`, `*.csproj` or the Segoe fonts (see `.gitignore`).
* Commit message: what changed and why; end with the Co-Authored-By line your harness specifies.

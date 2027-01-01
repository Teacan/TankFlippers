# Tank Flippers: Game State and Roadmap

_Last updated: 2027-01-01 (the new town, Sea Life in the mountain, the Reef Nursery)._ **Update this file every time you push** (move items, add the date).

| Date | What came in (details in section 3) |
| --- | --- |
| 2027-01-01 | A new town: a flat core by the sea, three suburbs on winding streets, country roads between them, hardly a slope. Sea Life Bay is a cave in the mountain now, far away from the zoo. And at the beach the Reef Nursery: six pens in the sea where you breed salt water fish. |
| 2026-12-31 | A cave for Sea Life Bay: halls and tunnels in a mountain with tanks set into the rock, a waterfall, a giant tank. You can walk through it with `-tf_cave`; it moves into the town with the rebuild. |
| 2026-12-31 | The animals of the zoo are whole again when you come from the town, and so are the rides in both parks. A second plan for the town (not built yet). |
| 2026-12-31 | Every property has a border: 146 plots with continuous fences, hedges and walls, gates that open by themselves, driveways for the job vans, one green for all lawns. A test that walks the whole town looking for gaps. |
| 2026-12-31 | Every street checked from above: closed kerbs, driveways to every lot, paint that lies on the slopes, walls beside Avenue 2. A test that measures it and draws a map of the town. |
| 2026-12-30 | Five packages from the idea list: clients with a dream tank and mishaps on the job, day / night / weather, traffic with manners and a car wash, fish families with rare colours, terrarium families with an incubator and shy customers. |
| 2026-12-26 | Wildwood Zoo is twice as deep: 20 enclosures with 171 animals, golf carts with two decks for your things, cobbled lanes, and an area of its own for aquariums, terrariums and vivariums. |
| 2026-12-25 | No empty halls: 35 new models fill the villa, the lab, the farm, the oceanarium, the lighthouse, Splashtopia, the manor, the zoo and the ocean park, bare back rooms got furniture, and the ocean park has six staff rooms. |
| 2026-12-25 | Decoration for the shop: 107 pieces to buy, hang up, play with and sell. 65 new paintings, posters and rugs instead of the old ones, in every room where a job takes place. |
| 2026-12-25 | Owner playtest, 8 points: cars modelled anew, an OPEN / CLOSED sign that really closes the shop, fish swim round things, floors reach the bottom, no gaps in tank corners, chests get clean, snails are pulled off by hand, a siphon you can see working. |
| 2026-12-25 | Townspeople have recorded voices instead of a synthesizer, their words can always be read, and everything on a tank is connected: cables, sockets, hoses, air lines. |
| 2026-12-25 | Voice chat for co-op with its own options tab: microphone, talk key, noise suppression, a test that plays you back. |
| 2026-12-25 | All NPCs reworked: 27 with a name and 52 passers-by from Blender, in the style of the players, with walks, gestures and faces of their own. |
| 2026-12-25 | Treatment jobs: six illnesses, the vet's case, unlocked at levels 8 to 10. Six more goofy animals, two per kind of home. |
| 2026-12-25 | Owner playtest, 25 points: high grass and bushes, photo mode, shop prices, voices, the glove, sweeping, shrinking into terrariums, the dentist's rooms, … Every house has real rooms. Performance measured again. |
| 2026-12-25 | Droppings, shed skins and rubbish can be picked out of a tank by hand, and you can see where they lie. |
| 2026-12-24 | Code clean-up. Dirt on leaves can be scrubbed off. A high five you can see. Performance measured and improved. The van's lettering. Vivariums. Aquascapes. |
| 2026-12-23 | Terrariums. Owner playtest, 9 points. New HUD and menus, tests without a window. Tank backdrops and floors. Flipper FM. Owner round 11. The street crew. |
| 2026-12-22 | Eight heroes. Solo start in the editor fixed. Owner rounds 9 and 10: terraced town, ocean park, a real zoo, doors. |
| 2026-12-21 | Owner rounds 7 and 8: relief and forest, big venues, decorate view, break-ins, water on the floor, drivable decor. |
| 2026-12-18 | Jobs in the town, carrying with real hands, Asset Store packs. |
| 2026-12-17 | The town and its stores, joining over Hamachi / Tailscale, shrink ray, repair bench, diving, gamepad, trophies, visual polish. |
| 2026-12-16 | Owner rounds 1 and 2: cleaning feel, workshop, FishBay, setup and night jobs. |

Legend: ✅ done and verified in an automated run · 🟡 implemented, needs more testing or polish · ⬜ planned

---

## 1. The original brief (from the project owner)

* A Unity simulator: **PowerWash Simulator satisfaction + House Flipper redesigning / replacing / rearranging**.
* Job: clean aquariums in people's homes, later big fish facilities and amusement parks.
* Core loop: **save the fish → empty the tank → clean the tank → refill the water → replace broken
  equipment → rearrange plants / add new decor (depending on the job) → put the fish back.**
* Own **aquarium shop** with tanks of different sizes and fish to sell; a **repair station** in the back.
* **Steal fish** from customers, with a penalty if they notice.
* **Compendium (Fishdex)** of collectible fish; saltwater vs freshwater fish need different water.
* High fish variety including rarities and goofy / funny / absurd / horrifying fish.
* **Multiplayer**, at least LAN, with no bugs, desync or bad connection issues; funny player interactions.
* Real-game feel: start screen, options, a little story, many jobs at different locations, steady
  progression, unlocks, different tools, a **phone** as the menu (orders, jobs, …).
* Up to 4 players, each with a different, cool character.
* Style: **modern cartoony and artsy** (think Roboquest). Windows PC, default **1920×1080** plus **2K** options.
* New Input System only. The terrarium and aquascape models are made in Blender (`Tools/blender`), everything else is procedural.

---

## 2. What is built

### Core and tech
* ✅ Single-scene architecture: `GameRoot` boots rendering, options, menus and audio; everything else is built in code.
* ✅ Procedural art pipeline: `MB` mesh builder; fish, props, characters, tools, rooms and tanks are all generated meshes.
* ✅ Custom URP shaders: toon (rim, band shading, dirt volumes, highlight pulse, viewmodel depth squash),
  glass (layered dirt), water (murk and level), outline (fullscreen, resolution-scaled), particles, sky.
* ✅ Synthesized sound effects (`Sfx.cs`), generated at startup. Music: ten songs made in FL Studio on the radio (`Radio.cs`, `Tools/music`).
* ✅ Options: resolution (1080p / 1440p / 4K / 900p / 720p), display mode, quality, outline, FOV,
  sensitivity, head bob, screen shake, UI scale, volumes. Saved in PlayerPrefs.
* ✅ Save slots (host-owned, `persistentDataPath/slotN.tfsave`) with autosave.

### Cleaning and job loop
* ✅ Tools: Hands, Net, Sponge (the Magnet Sponge upgrade cleans both sides; the magnet scraper is gone since round 11), Gravel Vac, Algae Brush, Siphon Hose, Pressure Washer,
  each with a viewmodel, sounds and particles.
* ✅ **Hands-on tools (2026-12-16, verified in Unity: compiles, `play`/`shop`/LAN tests pass):** contact tools leave the screen and sit on the surface
  you aim at, with the player's own arm reaching from the shoulder to a hand wrapped around the grip
  (`WorldTool`). Holding LMB switches to *hand mode*: the mouse moves the tool over the glass instead of
  turning the camera (`PlayerController.LookFilter`), and cleaning strength scales with how fast you rub.
  * Sponge: presses flat on the glass and soaks up grime (turns murky green, cleans worse); **R** wrings it out.
  * Gravel vac: tube stabs into the gravel, gravel swirls up the tube; it clogs, let go of LMB to drop the gravel.
  * Algae brush: long handle reaching in through the tank top, scrubs decor, plants and the inner glass.
  * Net: a minigame. Hold LMB at a tank to dip the net in; the mouse steers the hoop through the water
    (scroll = depth), fast sweeps scoop up fish they touch, fish flee and tire. Release LMB to lift it out.
  * Siphon hose (drain): click LMB 3× to pump the bulb, then hold LMB to keep it flowing; a J-hook hangs on the rim.
  * While a sponge is pressed on glass, the camera **leans in** (up to 0.45 m, along the line of
    sight, keeping 0.8 m from the contact) so the arm stays arm-length (`PlayerController.LeanTo`). Aim rays
    start at the upright eye (`LeanOffset` subtracted), so reach is unchanged.
* ✅ **Water trailer (2026-12-16, verified: `shop` fills a tank from the trailer hose):** filling no longer comes from the hand tool. Every van has a
  trailer with a FRESH (green) and a SALT (blue) tank. Grab a hose off its reel (E), drag it into the house
  (the hose follows your path around corners, has a max length that tugs you back) and hold LMB on a tank to
  fill it. E at the reel or G hangs it back up (it reels in). The server refuses filling without the hose.
* ✅ Dirt: per-surface R8 3D textures; glass has an inside algae layer and an outside smudge layer.
  Strokes are commutative (order-independent), so peers converge.
* ✅ Job tasks (`Task` enum): Catch, Drain, GlassIn, GlassOut, Gravel, Decor, Equip, Refill, Return, Junk, Rearrange.
  HUD checklist with live percentages. Payout popup with completion %, stars, bonuses and penalties.
* ✅ Fish handling: net (capacity grows with upgrades), bucket, release into a tank, drop, fish dry out on the floor,
  water type matters (wrong water makes fish sick), brackish if you mix.
* ✅ Equipment: filter, heater, light, air pump, skimmer slots; remove (hold E), install, broken parts.
* ✅ Full solo run verified by `TestBot.Play`: shop → phone → accept job → drive → net fish → drain → scrape →
  sponge → hose → pause → drive home → payout → leave to title.

### Shop, economy, collection
* ✅ Shop location with display tanks, shelves, posters, repair bench, sell bin, trash, delivery area, shop PC, van, bed.
* ✅ AquaMart purchases are delivered as packages (open with E); tanks come in tank boxes (unbox on the shop floor).
* ✅ Fish market: buy fish as bags; pour a bag into a filled tank.
* ✅ Repair bench minigame (timing bar, 3 hits) that consumes a Spare Parts Kit.
* ✅ Sell bin (equipment, decor, plants, fish bags), trash (junk gives XP).
* ✅ Stealing: F pockets net fish. Caught immediately if the client watches (fine plus XP loss); otherwise
  there's a chance at payout to be noticed. Pocketed fish come home with you.
* ✅ Fishdex: 91 species, 5 rarities, 4 flavours (normal, goofy, absurd, horror), seen/caught states, 3D icons.
* ✅ Shop display tanks sell fish overnight (chance from absolute glass cleanliness + decor beauty); shop report popup.
* ✅ Daily dirt regrowth on shop tanks **accumulates** (neglected tanks get filthier instead of resetting).
* ✅ Starter nano tank begins **without a filter**; the broken filter at the delivery spot is the repair tutorial
  (Barnaby's P.S. message explains it).
* ✅ `TestBot.Shop` verifies: repair → install → unbox → decorate → buy (plants, fish, spare parts) → plant →
  pour fish bag → sell → buy and unbox a new tank → feed → sleep (overnight sales) → steal at a job → payout.
* ✅ Saves store the **exact dirt volumes** (shop format v2, RLE; v1 saves still load). `TestBot.SaveLoad`
  round-trips identically. Bucket no longer duplicates on load; bucket fish survive saving.
* ✅ Payout: 10% floor plus 90% × completion, shows the job's full value, and the client complains below 35%.
* ✅ Tank info shows **absolute** glass cleanliness (job tasks still use progress relative to the starting dirt).

### Locations and story

* ✅ Finale needs **3+ stars**: a half-done Splashtopia job gets a refusal from Sharkowitz and goes back on the board.
* ✅ Paying the debt below level 9 explains the level gate in Sharkowitz's message.
* ✅ XP scales with completion as well as stars (a 0% job gives about 13% XP instead of 52%).
* ✅ Players arrive at job sites in front of the door, facing in (host in the middle); trash can sits next to the van.
* ✅ Glass task progress is weighted by each pane's starting dirt (clean panes no longer show 25% done at start).
* ✅ 12 locations (`Locations.Defs`): Shop, Grandma Edna, Dorm 4B, Dentist, Pemberton House, Sushi Zen,
  Villa Goldfinch, Dr. Kraken's Lab, BigFin Fish Farm, Oceanarium, Haunted Lighthouse, Splashtopia Mega Tank.
  Each is a procedurally dressed room or house with a client NPC, a van and tank slots.
* ✅ Story via phone messages (`Story` in `Jobs.cs`): inherited shop, AquaCorp debt, Barnaby tips, milestone
  messages, ending at Splashtopia (sets `Meta.ended`).
* ✅ Job board generation by level; the tutorial gives exactly one job (Grandma Edna) until `tutorialDone`.

### Multiplayer
* ✅ Host / join via LAN discovery (UDP 47777) or IP (game port 47770). Solo = host on localhost; it refuses
  joins (another copy of the game on the same PC used to walk into an open solo game).
* ✅ Internet play through a virtual LAN (2026-12-17, `Net/NetHelp.cs`). Hamachi and Tailscale networks count as
  **public** in Windows, and the firewall's "Allow access?" dialog only allows private networks by default (it
  also creates BLOCK rules for the unticked types, and block wins). Friends then got "MaxConnectionAttempts".
  * The host sees every address (`NetHelp.AddressLine`: "LAN 192.168.x · Hamachi 25.x · Tailscale 100.x") in the
    HUD, the pause menu and Phone › Crew.
  * **ALLOW IN FIREWALL** (pause menu + Crew app, built game on Windows only): runs `netsh` elevated (UAC prompt).
    It deletes every rule for the exe, then adds one allow-in rule for all profiles. The result shows as a toast.
  * Discovery also pings each network's directed broadcast, so Hamachi / ZeroTier hosts appear in the Join list.
    Tailscale has no broadcast, so you type the IP there.
  * A failed join shows the causes and how to fix them, with TRY AGAIN. `MaxConnectAttempts` is 12 (12 s).
  * Tested: `-tf_test netui` (addresses, pause, Crew app, join to a dead IP → NETUI OK). The netsh rule itself was
    not run here: it changes the PC's firewall and needs an admin prompt. Still not tried over a real Hamachi link.
* ✅ Event-sourced world sync; late joiners get snapshot chunks; per-surface dirt checksums every 4 s with
  repair; client-predicted cleaning.
* ✅ Verified by `Tools/lan.sh`: host and client clean the same tank simultaneously and the dirt checksums
  come out **identical**.
* ✅ 12 characters (Finn, Coral, Gus, B.L.U.B., Axel, Kevin, Major Bubbles, Olga, Spike, Dusa, Duke, Lou) with their own models and colours; see "Eight heroes" and "The street crew" in section 3.
* 🟡 More human heads and hands (2026-12-16, `BodyArt`): sculpted skull with jaw / chin / cheekbones, nose, lips,
  ears, brows, coloured irises, hairline-following hair and beards; five-finger hands with knuckles, nails and
  thumbs, an open and a gripping pose (`CharRig.gripping`). Still janky-cartoony on purpose. Remote players
  show their world tool on the surface and reach for it with their arm.
* ✅ Interactions: hose/washer knockback, shove, fish slap, emotes, dance, high five, chat, name tags.
* ✅ HUD shows HOST/CLIENT, player count, LAN IP, ping.

### UI
* ✅ Title screen with a live aquarium and all 12 characters, save slots, character select, host/join, options.
* ✅ Pause menu, toasts (de-duplicated), popups, chat, crosshair prompts, hotbar with icons, job checklist.
* ✅ One look for all of it since 2026-12-23 ("wet and inked", see section 3): glass panels, water-filled bars, key caps, aquarium windows.
* ✅ Phone apps: Home, Jobs, AquaMart, Fish Market, Fishdex, Messages, Bank, Shop, Crew.

---

## 3. In progress (where the last session stopped)

### The town is rebuilt, and Sea Life goes into a mountain (owner, 2026-12-31: "yes, rebuild it, but keep the Sea Life idea at the beach, as a breeding station with pools IN the sea where animals can be bred")
* ✅ **The town after plan 2**: a flat core by the sea (grid of avenues, stores on Main Street, harbour with piers), three suburbs (Hillcrest in the north, Willowbrook in the west, Coral Cove at the beach) on winding streets with dead ends to turn in,
  country roads between them, 7 km of streets in all. The ground lies between -3 and +7 m, the steepest street climbs 4.4 m over 150 m. Fences follow the ground and stand upright. The zoo is out in the east, Sea Life in the south-west, 925 m apart by road.
* ✅ **The cave** (`Cavern` = a rock volume meshed from a distance field, `SeaCave*` = halls, tunnels, tanks behind openings in the rock, `CaveLife` = who swims there and which zone is awake). Lamps behind the glass light only layer `Wet`, so water
  light never leaks onto the visitors' side. It stands in the town and is job 18: today's tanks, diving in, pole tools, visitors, all real. The old ocean park at the beach is gone (2,200 lines less, its rides, dolphin show and lifts with it).
* ✅ **The Reef Nursery** (`Nursery.cs`, `SeaPen.cs`, `WorldPens.cs`): a pier out to a platform with Captain Roe, steps down below sea level, a walk between six pens in the reef. Rent a pen ($180 for the first, dearer and at a higher level from then on), put a salt
  water pair in, and they breed: the tide keeps the water clean and the pen full, couples need no plant out here and feel more at home than in the shop, and 40 fish have room. Every pen wishes for a kind that Sea Life Bay pays extra for, its blue tub buys fish on the spot,
  and fish born here are worth more. Fish go home in bags in the van. A letter from the captain invites you at level 3.
* ✅ **No yard without a way in** (`YardGates.cs`): before the fences are put up, the plan is looked at from above, and every yard that is closed on all sides gets a gate into the next one.
* ✅ **The streets are alive where you are**: cars and walkers that are far away turn up again near the player, round a corner or behind the camera, so the suburbs aren't empty.
* ✅ **Outdoors is no longer over-bright**: less sun, a little more contrast and colour, chosen from a row of comparison pictures.
* ✅ **Checked** (2027-01-01, all silent, one at a time): streets, lanes, yards, land, traffic, town, play, shop, sky, meadow, dress, rides, venues, zoo, cart, night, setup, menus, load times, swimming, progression, cave walk, nursery,
  breeding, wishes, saves; with two players: van ride, job, breeding, nursery, diving in the cave.
* Co-op version **TF-1.0.29**: every player needs the new build. Old saves work: nothing in them depends on where a place lies.

### Animals in pieces, and a new plan for the town (owner, 2026-12-31: "the animals are partly broken", "the world is generated very oddly, the slopes are too steep")
* ✅ **Whole animals.** Seen from the town (not on a job there) heads, legs and coats hung in the air where an animal had stood when the town was built: they had been merged into the scenery (`Bundle`), or were hidden by their old place (`Sight`).
  Everything a script moves carries the marker `Moves` now (animals, cabins, carousels, swings, flags): it is never merged, and an animal is hidden or shown as a whole.
* ✅ Test: `-tf_test zootown` counts the parts of all 171 animals, looks into every pen from the town, and checks the cabins and the rides of both parks.
* ✅ **Town plan 2**: drawn, approved and built (see above).

### Properties with proper borders (owner request 2026-12-31: "can you enclose the plots properly? They are very open, fences don't run through, the colour of the lawn is different")
* ✅ **Who owns what**: every house, shop and block of flats in the streets has a plot that reaches to its neighbours', to the street and to the edge of its terrace (125 gardens), our shop, the three stores, Sparky's, Mega Mart,
  the gas station and Guppy Park have theirs, and so do the job lots (146 properties, 11 km of border).
* ✅ **Closed all round**: 5.6 km of fence in seven kinds (picket, boards, rails, iron between stone pillars, hedge, low wall, bamboo) that follow the slope without steps or gaps, one fence between two neighbours. Openings only for paths, driveways and
  car parks. Each job has a border that suits it: bamboo round the sushi bar and the koi garden, iron round the villa and the manor, rails round the farm.
* ✅ **Garden gates** at every path and behind every house. They swing open for whoever comes and fall shut again, made like the fence they hang in.
* ✅ **One green**: lawns of plots, job lots and the land between them have the same colour (measured on both sides of every border: 2.6 % apart at most). Inside a plot the grass is short, outside it grows high.
* ✅ **Driveways that work**: the van needs up to 9 m ahead of its spot to swing out, so the drive of every job lies there now (it was a loose opening beside the van). Parked cars at the houses stand on two paved strips behind a double gate.
* ✅ Sheds, vegetable beds, washing lines, paddling pools and trampolines in the gardens, so there is something to see over the fence.
* ✅ Test: `-tf_test plots` looks for gaps along every border, for fences through houses or trees, compares the greens, walks the whole town (168,000 m²) for places nobody gets out of and drives the van out of all 17 driveways.
* ✅ Costs 0.3 ms a picture outdoors (in front of the shop 4.2 → 4.4 ms, ring road 4.9 → 5.2 ms), nothing indoors, and a third of a second when the town is built.
* Co-op version **TF-1.0.28**: every player needs the new build.

### Do all the streets join? (owner request 2026-12-31: "check whether the streets are all cleanly connected, and send a top-down view of the map")
* ✅ **The network was sound**: 17 of 17 junctions connected, 27 streets, no dead end, 124 turns that meet without a gap, nothing in the way on 7.9 km of lanes.
* ✅ **What did not join, now fixed**: kerbs had no back face (a thin green slit between road and sidewalk along every street); centre lines and zebras floated or sank up to 3 cm where a street starts to climb; Mega Mart's car park had a strip of lawn instead of an entrance;
  the two pond jobs (Hendersons, Koi Garden) had no driveway at all; the kerb ran unbroken across every driveway (it is lowered now, 22 ways in); lawn slits in front of the stores' car parks; an open drop of 2 to 7 m beside Avenue 2 at Guppy Park and Mega Mart
  (a stone retaining wall with a railing now).
* ✅ Test: `-tf_test roads` rasters every street from straight above at 12 cm and also draws `map.png`, the whole town from above; `-tf_loc N` checks the town round a job.
* Co-op version **TF-1.0.27**: every player needs the new build.

### Terrarium families, an incubator and shy customers (package 5 of 5, 2026-12-30)
* ✅ **Nests**: two grown-ups of one family in a terrarium of your own (right climate, clean glass, no droppings, something to hide behind) leave a nest overnight: 1 to 4 eggs, plain brown, with golden dots (a special coat is in there) or in two colours that don't go together (a mixed couple). The tank card says how likely tonight is.
* ✅ **The incubator** (AquaMart, Setup, Terrarium, $160, level 2): take the nest out by hand, put it under the dome, turn the dial. The eggs show how they feel: they wobble with joy, shiver (too cold) or sweat (too hot). Two nights at the right temperature, three at an almost right one; far off costs an egg a night. Then small faces look
  out, and the young ones move into a terrarium in a box and grow up in two or three days. Whoever throws a nest gets scrambled eggs.
* ✅ **Coats are inherited**: every coat (Albino, Blizzard, Banana, Snow, ...) belongs to a family. Two parents in one coat pass it on three times out of four, one alone about every third time.
* ✅ **Four hybrids** that nobody sells: Leopard Dragon, Popcorn Snake, Bubblegum Frog, Undecided Chameleon. The Fishdex has them on its *Family* page, with a new reward for twelve hybrids.
* ✅ **Shy customers**: now and then somebody comes in who dreams of exactly the animal they are afraid of. Take a calm one in the Grabby Glove, look at them, hold [E]: their courage grows, the animal's nerves too. When it tenses up, let go until it has calmed down. Courage full: they buy it for half as much again, at least $30 more (or leave a tip if the
  animal is not for sale). Nerves full: it jumps, and the customer runs out screaming. New trophy: Exposure Therapy.
* ✅ Fixed on the way: a customer whose spot was taken by a player walked round and round the crew. Now they settle where they stepped aside (`World.MakeRoom`, `Npc.SpotTaken`). The how-to line of a tool no longer covers the bottom of the key prompts.
* ✅ Tests: `-tf_test nest` (parts with `-tf_what`), `TF_MODE=nest Tools/lan.sh`. The shop save keeps format 10; older saves load (checked with real ones in format 4, 5, 6 and 9: `-tf_test oldsaves`).
* Co-op version **TF-1.0.26**: every player needs the new build.
* Needs a human at the controls: whether calming an animal is fun or too easy, and whether two nights in the incubator are the right wait.

### Fish families and a Fishdex that pays (package 4 of 5, 2026-12-30)
* ✅ **Breeding**: two healthy grown-ups of one kind in a clean tank with a plant lay eggs overnight (more likely with food, a heater and several plants). They hatch a day later, the young are grown up after two or three days. The tank card says how likely tonight is, or
  what the couple is missing. A tank has room for a certain number, then it stops. [P] on the price tag goes on to **not for sale** (a little "Nursery" sign hangs on the glass), so nobody buys the parents. Barnaby explains it in a letter as soon as a tank has a couple.
* ✅ **Rare colours**: Albino, Golden, Neon, Galaxy for all fish species, worth two to eight times as much. They turn up by chance (5 %) and are inherited (two parents of one colour: three out of four). The FishMart has a coloured **special of the day** now and then, one only.
* ✅ **Eight hybrids** that no shop sells: Rock Star, Laser Swordtail, Traffic Tang, Club Sandwich, Clownpuffer, Fallen Angel, Sea Unicorn, Twilight Tetra.
* ✅ **Fishdex**: new tab *Family* (hybrids as shadows, their parents half known, all colours so far), rare colours on every page, 13 **collector's rewards** (money and four pieces no shop has: Golden Guppy, Giant Pearl, Galaxy in a Bowl, Family Tree). New trophies: Stork Service, Colour
  Blind Date.
* ✅ Tests: `-tf_test breed` (parts with `-tf_what`), `TF_MODE=breed Tools/lan.sh`, `-tf_test fish -tf_morph 1..4`. Shop save format 10; older saves load.
* Co-op version **TF-1.0.25**: every player needs the new build.
* Needs a human at the controls: whether breeding earns too much or too little over a week of play.

### Traffic with manners and a car wash (package 3 of 5, 2026-12-30)
* ✅ **Zebra crossings**: people walk on over the street and round corners instead of turning back at every junction. At lights they wait until the cars have red (and enough time is left), elsewhere cars stop for them. Cars that turn off let them finish.
* ✅ **The van among the traffic**: standing first at a red light nobody honks; sleep through the green one and the car behind honks and shouts. Run a red light and cars brake with squealing tyres, honk and shout, people jump. All players see the same lights now.
* ✅ **The Soapy Whale**, a car wash beside the gas station (which moved 6 m to the east): driving makes the van muddy (rain more so; after about 2.4 km it is filthy and somebody writes WASH ME on the back window). Drive in, stop, $12: brushes, foam, rinse, sparkle.
  A clean van earns a small tip (6 % of the pay, at least $5) at the next job. Whoever stands in the bay on foot is scrubbed as well. New trophy: Bubble Bath.
* ✅ **Gamepad chat wheel**: hold LB + RB, point the right stick (or the d-pad), let go: four quick phrases, wave, dance, hand up, or the chat line.
* ✅ Tests: `-tf_test traffic` (parts with `-tf_what`), `TF_MODE=traffic Tools/lan.sh`, `pad` covers the wheel. Old saves load; the van starts a little dusty.
* Co-op version **TF-1.0.24**: every player needs the new build.
* Needs a human at the controls: driving into the bay with the trailer, a real gamepad, whether the honking is funny or annoying.

### Day, night and weather (package 2 of 5, 2026-12-30)
* ✅ **A clock** that runs by itself (a day = 24 minutes, the same for everybody): dawn, noon, a red evening, a night with a moon. It stands next to the day in the HUD and on the phone. Sleeping jumps to the next morning at eight; night jobs start at ten in the
  evening. The *day* still counts as before (a job done or a night slept): the clock changes nothing about orders, animals or money.
* ✅ **After dark**: 271 street lamps with a glow, about every second window lit, headlights and tail lights, the van's beams on the road. In rooms the ceiling light takes over, so nobody has to clean in the dark.
* ✅ **Weather** in spells of three hours (first day always fine): sun, clouds, fog in the morning, rain. Rain falls only outside, makes the streets shine (puddles, rings, long reflections of the lamps), rattles on the roof, brings out the umbrellas and makes the
  van brake about 28 % later.
* ✅ Test: `-tf_test sky` (parts with `-tf_what`), `TF_MODE=sky Tools/lan.sh` (the guest's clock follows the host's). Old saves load and start at eight.
* Co-op version **TF-1.0.23**: every player needs the new build.
* Needs a human at the controls: how driving feels in the rain, and whether nights are too dark or too long.

### Dream tanks and twists (owner's go for the backlog, 2026-12-30: package 1 of 5)
* ✅ **Dream tanks**: a client who wants new decorations mostly names one of nine themes (nature, reef, zen, pirate, haunted, nonsense, fairy, luxury, space). The boxes in the van hold pieces of the theme and one or two that somebody ordered by mistake.
  A live **style score** in the checklist rates theme, variety, spread, room, tall ones at the back and whether everything stands, and says what is missing most. It only ever adds: up to +40 % tip and +30 % XP, never less pay (owner's decision).
* ✅ **Twists** from level 3 on, about every third job, shown on the job card: *Rush* (a bonus that melts, the pay stays), *VIP fish* (wears a crown; its mood drops on the floor, in long net rides and dry buckets; dead = the lawyer's bill), *Runaways* (two to four
  animals lie on the floor when you arrive, arrows show them), *Flood* (brown puddles to mop).
* ✅ Two trophies (Taste Maker, Crisis Manager), two letters from Dispatch. Old saves load (the new fields sit at the end of `Meta`).
* ✅ Test: `-tf_test wish` (parts with `-tf_what`), `TF_MODE=wish Tools/lan.sh` (the guest joins a flooded pirate job late, mops and decorates).
* Co-op version **TF-1.0.22**: every player needs the new build.
* Needs a human at the controls: whether the rush times feel right and whether the tips are worth the effort.

### Owner feedback round (2026-12-16), worked through in this order
1. ✅ Bubbles kept rising in a drained tank. Now they only emit while water covers the air stone, live just long
   enough to reach the surface and pop there; the rate comes from working air gear (pump 26/s, filter 9/s, else 3/s).
2. ✅ A bucket thrown at the customer got stuck and hit them every frame (-$10 each time). The server now remembers
   who a prop bonked, pushes it out of the hit sphere and replicates the rebound as a new throw (one hit, one fine).
3. ✅ Looking at a side pane from the front hit the air pump on the floor behind the tank. The glass-ignoring aim ray
   now only counts when it crosses at most one pane *into* the tank it hits (`PlayerTools.ThroughGlassOk`).
4. ✅ The shop's back room was unreachable: the main room's back door was cut at x = -4.5 (wall 1 runs +x to -x)
   while the back room's door is at x = +4.5, and the big starter tank stood in front of the wrong one. The door
   is now at x = +4.5 (delivery pad behind it), doorways are keep-clear zones for unboxing tanks, and old saves
   move a tank out of a doorway (with its contents).
5. ✅ Dirt is 100 % visible. Causes of "counted but invisible" dirt: (a) the shaders hid dirt below ~0.3 behind a
   noise threshold, now any dirt shows at least as a thin film; (b) prop dirt filled the whole bounding box, so air
   and interior voxels counted (16-76 % of voxels per prop are real surface): `DirtSurface.MaskToMesh` keeps only
   voxels that shade the mesh; (c) the pane columns under the corner posts stay clean. At 88 % (relative) the
   remaining dirt of a layer gets a soft pulsing outline (`_DirtReveal`, toon + glass). Test: `-tf_test dirt`.
6. ✅ Fishdex levels: 1 seen, 2 caught on a job, 3 **collected** = it has lived in one of your shop tanks
   (`World.DexIfShop` on every fish spawn / move). Buying is no longer "caught"; loading a shop registers its
   fish silently (old saves keep 2 = caught). Phone: Seen / Caught / Collected counts, gold star = collected,
   outlined star = caught; the detail card says what is missing. Save slots show "N collected".
   Tests: `shop` prints DEX SHOP OK, `play` prints DEX JOB OK.
7. ✅ The client's things go back in. `PopulateJob` records the client's decor and equipment slots; the van
   (and `Cmd.Travel`) refuses to leave while any decor is out of a tank or an equipment slot the crew emptied has
   no working item (broken gear: install the replacement from the van). The van and trash refuse the client's
   intact items. The job panel shows a pulsing "Put back in the tank: …" row, and the van prompt says the same.
   Items lost for good (fell out of the world) are fined at payout (1.5 × price + $10 each).
   The list is a network-only tail on `Op.Meta` (`World.jobOut`). Test: `-tf_test putback` (slot 4) prints
   BLOCKED OK, PUTBACK OK, REPLACE OK.
8. ✅ In-hand cleaning (`Gameplay/Tools/ToolsInspect.cs`): hold a dirty object and press **F**. It comes up close
   (slight zoom, no walking), the left hand holds it from below and re-grips smoothly as it turns, a small hand
   scrub brush sits in the right fist. **RMB + mouse** turns it, the mouse moves the brush, **LMB** scrubs (the brush
   sticks to the object and slides along edges instead of slipping off), **wheel** zooms, **F / E / Esc** done,
   **G** drops. Hits use the real mesh triangles (`MeshRay`), not the box collider, so every spot is reachable.
   Scrubbing in hand is the strongest way to clean decor. The HUD moves the name/bar up and the prompts down
   while inspecting. Test: `-tf_test handclean` prints HANDCLEAN OK (e.g. 0 → 0.78 → turned → 0.84).
9. ✅ Human arms (`Art/Characters/ArmRig.cs`): shoulder → elbow → wrist two-bone IK, a shirt sleeve with a rolled-up cuff
   at the elbow, a bare tapered forearm and a hand whose fingers ease open / closed (hand meshes cached per
   quantized pose). Used by the world tools (sponge / magnet: palm flat on the back, fingers over the edge;
   poles: a fist at a comfortable spot on the handle) and by every first-person viewmodel (tools only place a
   "Wrist" marker; fingers breathe at idle, squeeze while working, snap shut on a grab, open for wave / high five).
   Out of reach the shoulder slides forward before the arm stretches; the camera leans closer (0.46 m).
   Also fixed: the gravel vac vanished while the aim crossed a rock or fish (now tests the gravel collider
   directly), and its viewmodel sat below the screen edge. Test: `-tf_test arms` (shots a00–a14).
10. ✅ Customers react to tools (hose, washer, shove, fish slap, thrown props). Server: `Op.NpcReact`,
    `Cmd.NpcGag`, annoyance that builds up and fades, lines, fines. Every human head now has six expression
    meshes (`BodyArt.FaceParts`: neutral, shocked "O", angry gritted teeth + brows down, laughing ^ ^ with a
    big open mouth, sputtering > < with puffed cheeks and spitting water, dizzy spiral eyes + tongue) and
    `CharRig.expr` swaps them. Body language (`CharRig.ReactPose`): bonk = head snaps back, rubs it, sways,
    stars circle the head; spray = shields the face and turns away, then shakes the water off like a dog
    (or "wheee" arms up when they laugh, fist shaking when angry); shove = stumbles back windmilling;
    fish slap = head whips away, hand to the cheek, wipes the slime off. Soaked NPCs turn darker and glossier
    and drip, drying over ~25 s. Name tags fade out up close. Test: `-tf_test faces` (shots e00–e15).
11. ✅ Outdoor backyard pond jobs: **The Hendersons' Backyard** (loc 12, level 2: suburban garden, BBQ,
    gnomes, shed, picket fence) and **Tanaka Koi Garden** (loc 13, level 5: bamboo fence, stone lanterns,
    maples, raked gravel, stepping stones). The van parks on the road, you come in through the garden gate.
    A pond is a tank style (`TankSpec.frame = 7`, `Pond`, so no save-format change): sunk into a hole in
    the lawn, opaque liner walls (dirt layer 0 = algae, no outside smudges, no "outside glass" task), a ring
    of coping stones 25 cm above the grass, floating lily pads that ride the water level, green pond water,
    filter / air pump on the edge. Pond fish (`FishDB.RollPond`): new Comet Goldfish, Shubunkin, Golden Orfe,
    Sterlet, Butterfly Koi and the Lawn Gnomefish (plus Koi, Goldfish, rarely Bone Koi), appended so saved
    ids stay valid; pond decor is stones, wood, hardy plants and gnomes.
    While there's water in it, an invisible wall (`Layers.PlayerBlock` = 16, only players collide with it)
    keeps you out; **once it's drained you can climb in** and scrub the walls up close, and stone steps in a
    corner take you back out. On pond walls the scraper is a plain blade (no magnet), the sponge and washer
    clean the inside, hand tools reach 2 m (you bend down), the long brush reaches 3 m across. Task names say
    "pond walls / pond bottom", the aim label says "Pond". Test: `-tf_test pond -tf_loc 12|13` (prints POND
    BLOCK / ENTER / SCRAPE / EXIT / JOB OK).

New tests: `Tools/run.sh -tf_test fixes` (GLASSAIM / BUBBLES / BONK OK lines), `-tf_test dirt` (REVEAL OK + shots). `-tf_test inspect -tf_slot N`
loads an existing slot without deleting it and logs the shop layout; the `shop` test prints `BACKDOOR OPEN`.

### Owner feedback round 2 (received 2026-12-16), queued after round 1
1. ✅ Sponge grime (2026-12-17): fills by the area of dirt soaked up (~0.3 m² of thick dirt per sponge, so a
   tank side or two of smudges), and a grimy sponge cleans clearly worse (a filthy one at ~20 %). Shown as a
   bar on the sponge's hotbar slot with a yellow [R] badge from 50 % (pulsing when filthy).
2. ✅ Air pump timer (2026-12-17): unplugging a working pump from a tank with live fish starts the air running
   out (40–100 s by fish count, doubled with a running filter). The tank card gets an Air row with the seconds
   left; low on air, the fish crowd the surface, and at zero they die one by one. Plug any pump back in and
   the air recovers. Replicated with `Op.Air` (in snapshots too).
3. ✅ Shop tanks stay clean longer (2026-12-17): overnight algae grows by how clean the glass already is (a
   sparkling tank gains ~3.5 % a night, a grubby one 20 %), and the gravel dirties by its own cleanliness. Moss
   balls / Anubias cut algae growth, Carpet Grass keeps the gravel cleaner.
4. ✅ Shoving players through walls in multiplayer (2026-12-17): after every move the controller checks the line
   from where it was to where it is against walls (`Layers.World`); crossing one puts you back. Catches overlap
   recovery from a remote player's capsule as well as shoves.
5. ✅ Thrown items sometimes fall through the floor (2026-12-17): `World.SafeGround` keeps throws, landings, drops
   and bounces on this side of walls (checked from the thrower's chest) and on a floor, with a fallback under the
   thrower. A throw that starts with the hand through a wall starts in front of it.
6. ✅ Scrubbing (2026-12-17): you move at 45 % speed while a contact tool is on a surface and are held at the
   distance you started from (sideways is free). Sweeping past a pane's edge (or across a fish) keeps the tool
   on the surface, sliding along the edge, instead of dropping the stroke.
7. ✅ Cleaning table (2026-12-17): the Pro Cleaning Table ($240, AquaMart > Setup; Barnaby also sends one at level 2)
   arrives as a burgundy leather suitcase with gold piping and brass corners. Hold it and press F: it unfolds
   (legs, lid as a quilted backboard with strapped brushes, ring-light magnifier). Hold a dirty ornament and press
   E to clamp it in the brass gimbal over the velvet turntable; work at it with E: the camera leans in, RMB turns
   the object freely, A/D spin, W/S tilt, Space runs the turntable (hold the brush still and it cleans rings), LMB
   scrubs 1.8x faster than in the hands, the ring light outlines every speck. Q takes it, hold F folds the table.
   Turning is replicated (`Cmd.TableTurn`), so everyone sees it.
8. ✅ Bucket (2026-12-17): wire bail on two ears with a grip (was a full ring through the bucket), and water inside
   (tank water shader, foam rim), so the fish swim in it.
9. ✅ Tank card (2026-12-17): bottom-right card for the tank you look at: kind, water type and volume in a
   coloured header, bars for water / glass (walls) / gravel (bottom), fish count with sick, dead and cloudy.
   It lingers 1.4 s after you look away. The prompt lines no longer carry tank stats.
10. ✅ Standing in a tank (2026-12-17): you wade at 55 % speed with splashes and a warning; every ~0.4 m of
    walking has a chance to squash the nearest fish under your feet (`Cmd.Stomp`, the server picks and checks).
11. ✅ Unreachable spots (2026-12-17): prop dirt is masked to surface points visible from outside (depth maps from
    14 directions), so faces hidden inside a model or deep in cracks hold no dirt; props auto-finish at 97.5 %.
    The `cleanfeel` test brushes all 56 prop models from 26 sides: all reach 100 %. Found on the way: 84 fish
    meshes had NaN vertices (`Pow(sin(PI), x)` at fin ends), fixed.
12. ✅ Gravel swap (2026-12-17): six gravel bags in AquaMart > Tanks (river, fine sand, black, neon, white reef sand,
    plant soil). With the tank drained, the fish out and the decor/plants out, hold E on the gravel with empty
    hands to scoop the old bed out (the bed sinks; `Cmd.Scoop`), then pour a bag in (`Cmd.Pour`): it runs in
    over ~2.4 s, fresh and clean. Pouring into water clouds it. Job task "Swap the gravel" from level 3 (a bag
    per tank waits by the van, half credit for scooping, half for pouring). Replicated with `Op.Gravel`.
13. ✅ Stranded fish (2026-12-17): once the water is too shallow for a fish's size, it lies on its side on the
    gravel flopping and hopping about, and dies after ~13–19 s (staggered). Warning toast, "N stranded!" on
    the tank card. Toasts now always stay above the card.
14. ✅ Perks (2026-12-17): one perk point per level; a ★ Perks phone app with seven perks of 2–3 ranks, later
    ranks gated by level: Elbow Grease (+15 % scrub speed), Thirsty Sponge (+40 % grime capacity), Pressure Pump
    (+35 % hose speed), Smooth Talker (+8 % job pay), Haggler (−10 % shop prices, shown struck through), Comfy
    Sneakers (+8 % speed), Fish Whisperer (fish get sick half as fast). Level-up toast points to the app; the home
    icon shows unspent points. Saved in Meta (older saves load with no perks).
15. ✅ Customers walk through walls (2026-12-17): `NavGrid`, a lazily probed 0.25 m grid with A* and string-pulling;
    NPCs walk the path, a goal inside furniture walks to the closest free spot.
16. ✅ Room lighting (2026-12-17): a light switch by the shop's front door. Switched off, the room lights and
    lamp bulbs fade out, sun and ambient drop to a blue evening, and the glass and water only show the light
    around them, so the tank LEDs light the shop. Replicated with `Op.Lights` (snapshots too); resets per location.
17. ✅ Tank LEDs (2026-12-17): a plugged-in LED is a spot light in the hood with animated water caustics (a
    procedural cookie masked to the tank floor), coloured by model (warm bar, pink spectrum, blue reef). Without
    one the water looks dim and bluish. The LED model only glows while installed and flickers when plugged in.
18. ✅ Build tanks from the ground up (2026-12-17): new tanks from a Tank Box come bare (no gravel), so you pour
    gravel, add decor, fill and stock them yourself. New **setup jobs** ("✚ NEW TANK SETUP" on the board, from level 2,
    on about half the boards): the client's new tank is bare and dry, and everything they ordered is laid out by the
    van (their gravel bag, the four pieces of boxed gear, 2–4 boxed decor pieces, bagged fish). Tasks, shown in
    order: pour the gravel, decorate, install the gear, fill with the right water, add the fish (bags are refused
    in a dry tank), wipe off the delivery fingerprints. Released fish belong to the client (fines if they die).
    The tank prompt now says what an empty tank needs next instead of offering to feed fish that aren't there.
19. ✅ Multi-tank jobs (2026-12-17): catch, drain, refill and return are tracked per fish and per tank, so one tank
    after the other works (each fish counts as caught once, even if put straight back).
20. ✅ Plant effects (2026-12-17): every plant has one effect, shown on its AquaMart card and summed on the tank
    card ("✿ less algae · more air"): less algae (moss ball, anubias), more air (sword, kelp), clearer water
    (vallisneria, sea fan), healing (java fern, staghorn), sells for more (ludwigia, anemone), popular (brain coral),
    cleaner gravel (carpet grass), glows at night (mushroom coral), a daily mystery (cactus) and fake (plastic: buyers
    notice). Several of the same kind stack with diminishing returns.
21. ✅ Shelves (2026-12-17): the left sales-floor shelf is now "Gear for sale" and the back-room shelf is storage
    (4 boards x 3 spots each). Hold anything and press E at a shelf to put it on the nearest free spot (`Cmd.Shelve`);
    E picks it back up. On the sales shelf a price tag shows what shoppers pay: list price x 0.55–1.1 by how clean it
    is, BROKEN for broken gear (won't sell). Shoppers now also come in for the shelf and buy (more likely when
    clean). Shelf spots are saved. Repair + clean broken gear from jobs, then sell it: a refurbishing loop.
22. ✅ Decor Studio (2026-12-17): a craft table in the back room (cutting mat, pegboard, glue gun). Arrange 2–8
    pieces on the mat with normal placing (stack them, turn with Q/R): decor, stones, plants, even junk (boots,
    cans, socks). E with empty hands glues them into one new decor piece exactly as arranged, named from its
    parts ("Lava Castle", "Triple Rock", "Booted Shipwreck"), worth 1.25x the parts with a beauty bonus. Glue won't
    stick to grime: pieces must be 80 %+ clean. Creations go in tanks, get dirty and clean like any decor, sell, and
    are saved and sent to late joiners (`Op.PropParts`).
23. ✅ FishBay (2026-12-17): a phone marketplace app (⚓, tenth icon). Seven new listings every morning, the same on
    every peer (seeded by the day): gear in four conditions (new in box ~90 %, used and working ~55 %, filthy ~30 %,
    for parts ~10 % and broken), a pre-owned decor piece, and a mystery box or a bundle of spare parts kits. Titles
    are written by the sellers ("Smart Heater L@@K barely used"), who have star ratings. Gear above your level can be
    bought here. Orders arrive on the delivery pad as described: grimy, broken, or boxed. Sellers under 2.5★ sometimes
    ship a wreck and then message you "no refunds". Bought listings show SOLD (`Cmd.BayBuy`, saved in Meta).
24. ✅ Night jobs (2026-12-17): a ☾ Night phone app (twelfth icon, unlocks at level 3) offers two jobs each night,
    with no pay because the stolen fish are the pay. You're home by morning, and the day advances.
    * **Moon Lake Nature Reserve** (location 14): drive one of four jet boats from the dock (W/S throttle, A/D steer,
      Shift boost, [F] hop out at the dock). Stop near bubbling water and cast your rod (see the playtest section of
      2026-12-23; it used to be a net you hauled in with [E]). A ranger boat patrols the lake with a sweeping searchlight (a real spot light and
      a beam cone). If he holds you in the beam, he chases you at 9.3 m/s with red and blue lights and radios the
      police. That starts a 70 s timer to get back to the van. If he pulls alongside your boat, you're busted.
    * **Villa Goldfinch at night** (location 15): a dark house (moonlight and tank LEDs) with a named prize fish.
      Running fills the noise meter fast; walking fills it slowly; crouching makes no noise; flopping fish on the
      floor and throwing things are loud. At 100 Lady Goldfinch wakes, the lights come on, and she searches. If you
      stay out of her sight cone (shorter when you crouch), she goes back to bed. If she sees you, the police have
      40 s and she chases you with her handbag.
    * Busted: a fine of $150 plus half the loot's value (+$150 at the villa), the hot fish are confiscated, and
      police interest goes up by 35. Clean getaway: interest +4, or +15 if the alarm went off.
    * **Heat:** every stolen fish sold to a shopper, at the sell bin or overnight raises police interest, more with
      each one that day. Sgt. Haddock warns you at 45 and 75. At 100 the police raid the shop: every hot fish is
      confiscated, you pay a fine of $250 plus their value, and interest drops to 30. It cools by 18 each night. A
      hot flag per fish is saved (`ShopFormat` 4) and replicated.
    * Net: `Op.Night` (37) for boats, ranger, spots and alarm state, in the late-join snapshot. `Cmd.Night/Unboard/Poach`
      (52–54) and `IK.Boat`. Server logic is in `Game/World/WorldNight.cs`; boats, searchlight and night HUD are in
      `Gameplay/Views/NightView.cs`. Test: `-tf_test night` (q00..q14).

Also fixed in the workshop batch (2026-12-17): the gravel bags had been inserted in the middle of ItemDB, which
shifted the ids of the bucket, package and junk (older saves would have loaded the bucket as a gravel bag); new
items now always go at the end. Things still held when you leave the shop for a job used to vanish: they're now set
down where you stood and saved.

### Visual polish pass (owner request 2026-12-17: "polish the visuals: phone, characters, objects, environment, houses")
1. ✅ House exteriors (2026-12-17): every building now has a real outside instead of the inside wallpaper:
   `Art/Places/HouseArt.cs` builds the skin from an `ExtStyle` (siding, brick, stucco, boards or corrugated metal; gable, hip,
   gambrel or flat roofs with shingles, clay tiles or metal), with plinth, corner boards, cornice, gutters and
   downspouts, framed windows with sills, shutters, window boxes and striped awnings, door canopies or a columned
   portico, porch lights, house numbers, chimneys and rooftop AC units. Each location has its own style (Edna's pink
   cottage, the Villa's hip-roofed stucco with a portico, the red gambrel barn with sliding doors, Sushi Zen's
   lanterns, glowing signs for the dentist, Kraken Labs, the Oceanarium and Splashtopia, a real lighthouse tower with
   a turning beam). Set `RoomStyle.ext` to give a room an exterior.
2. ✅ Yards and streets (2026-12-17): `Locations.Yard` adds lawn to the horizon, sidewalks and curbs, the van's
   driveway, stepping-stone paths, hedges, flower beds, mailboxes, fences, benches, planters and street lights (lit
   at night). Across the road: neighbour houses (residential), a crop field with silos and hay bales (rural), or a
   beach and sea (coastal). Grass tufts are unlit so the outline pass no longer inks them black. Tour test:
   `-tf_test tour -tf_ext 1` adds street, corner and across-the-road shots.
3. ✅ Phone redesign (2026-12-17): `UI/Kit/IconPainter.cs` rasterises vector (SDF) art: a drawn glyph per app on a
   shaded squircle, soft drop shadows, wallpaper waves. The case takes the player's colour, with side buttons, a rim
   light, a camera notch and a glass sheen. The home screen has a big clock, the weekday, and a widget with money,
   level, XP and today's job. The status bar has drawn signal and battery icons. App headers take the app's colour
   and icon. Checked at 1080p and 1440p.
4. ✅ Characters (2026-12-17): the box torso is now a lofted body (`CharArt.Loft`, superellipse rings): hips and
   seat in the trouser colour, a belt with a buckle, a waist, chest and sloped shoulders, with belly support. Arms and
   legs taper, with a shoulder cap; trousers have turned-up hems; sneakers and shoes have soles, toe caps and laces.
   `CharLook.top` picks the clothing: t-shirt with short sleeves and a pocket (Finn), button shirt with collar and
   placket (Gus, police, ranger, …), sweater with ribbed hem and a chest stripe (Edna, chef), or a wetsuit with a zip
   and a contrast stripe (Coral). Lab coats are a second loft that hangs open; aprons have straps and ties. Idle arms
   hang slightly away from the hips and breathe. New gallery: `-tf_test chars` (ch0..ch6: all looks, front, side,
   three-quarter, close-up, walking).
5. ✅ Van (2026-12-17): `Art/Places/VanArt.cs` replaces the stacked boxes with an extruded side profile (sloped windshield,
   short hood, bevelled edges), tinted glass with sheen, door seams and handles, mirrors, wipers, a grille with chrome
   bars, round headlights, indicators, bumpers and plates, split rear doors with tall tail lights, wheel wells,
   detailed wheels (sidewall, steel rim, lug nuts), a roof rack with ladder and hose reel, the shop logo badge, a
   slogan, and a big goldfish mascot on the roof. Same collider as before. Tour `-tf_ext 1` adds a van close-up (`f_van`).
6. ✅ Paintings and hedges (2026-12-17): `EnvArt.Painting` draws real pictures with vertex-colour gradients
   (mountain sunset, seascape with sailboat, goldfish portrait, abstract, flowers in a vase; seed 77 is Great-Uncle
   Barnaby in his captain's hat) in gilt, wood or black frames with a mat board. Hedges are clipped box hedges with a
   tileable leaf texture (`HouseArt.HedgeMat`) instead of sphere bumps that the outline pass inked into bubbles.

### Town, drivable van and stores (owner request 2026-12-17: "make the world prettier and fill it, make the van drivable, add shops you can drive to: fish store, electronics store, custom aquarium builder")

Verified on 2026-12-17 with the new `-tf_test town` (TOWN OK, screenshots t01..t16) and the full regression run below.

* ✅ **Town** (`Game/Places/Town.cs`, art in `Art/Places/TownArt.cs`): the shop now sits on Main Street, a 280 m long two-lane road with
  sidewalks, kerbs, crosswalks and a roundabout with a fish statue at each end. Neighbours on both sides (bubble tea house,
  laundromat, bakery, diner, barbers, bookshop, bait & tackle, post office, apartments, houses with yards, mailboxes and
  parked cars), a Mega Mart with a car park, a gas station, Guppy Park (fountain with a spitting fish, playground, flower
  beds, benches), street lamps, hydrants, bus stops, bike racks, billboards, street trees, a forest belt and hills.
  Decor is batched into a few big meshes; colliders are plain boxes; invisible walls keep everyone in town.
* ✅ **Street life** (`Gameplay/Views/TownView.cs`, simulated on every peer, not replicated): 9 cars drive the loop, brake for
  each other, players and the van, and honk when blocked; 16 pedestrians stroll the sidewalks and the park, stop for you,
  chat in speech bubbles, jump when you honk and go flying ("My hip!") when the van hits them; shopkeepers greet you,
  wave and look at you. Store display tanks only simulate fish within 50 m of the camera.
* ✅ **Drivable van** (`Gameplay/Player/VanDrive.cs`, in town only): [F] at the van gets in (driver first, up to 3 passengers),
  [W]/[S] drive and reverse, [A]/[D] steer, [Shift] boost, [Space] handbrake drift with tyre smoke, [LMB] honk, [F] get out
  (when slow). Chase camera with mouse orbit and wall avoidance; the water trailer follows on its hitch (jackknife clamp).
  Box collision with slide-along, crash thud + camera shake. The driver streams the pose (`Cmd.VanPose`, server
  validated and clamped); everyone else sees it through `Op.Van`. Leaving a job still uses the phone (job travel is
  unchanged); the van is parked back home when you come back.
* ✅ **Van cargo**: [E] on the van while holding something stashes it (up to 12, not buckets / tables / parts); parking
  back at the shop unloads everything onto the delivery pad. Cargo survives saves and job travel.
* ✅ **Reef & Ripple** (fish store, east): 10 display tanks with live fish (fresh + salt, a featured "fish of the week"),
  gondolas with plants, decor, gravel, salt and food, bubble columns, mobiles. [E] on a tank buys a fish into a bag you
  carry (more of the same species go into the same bag, up to 10); [E] on a shelf item buys it into your hands.
  15% cheaper than the phone, and it stocks one rarity tier above FishMart for your level.
* ✅ **Sparky's Spares** (electronics, west): every equipment type plus Spare Parts Kits, tool upgrades on a pegboard
  shelf, a TV wall, a neon OPEN sign. The **repair desk** fixes a broken filter / heater / pump you hold on the spot for a
  fee (a quarter of its price, min $8).
* ✅ **Glass Act** (custom aquariums, far east): showroom tanks, a stock plinth with the standard tank boxes, and the
  **custom-tank designer** at the counter ([E]): width 60–240 cm, height 40–90 cm, depth 35–80 cm, 7 frames, 5 stands,
  6 backdrops, live preview on a podium, litres / price / build time / level shown. Ordering costs money and takes
  30–75 s; the tank grows on the build bay behind the glass partition and lands on the pick-up pad (or is delivered to
  the shop if you're away). The box unpacks into a bare tank of exactly that size (`ItemDB.CustomSpec`).
* ✅ Prices on yellow shelf tags (refreshed live: "Lv 4" when locked, "OWNED" for tools you have).
* ✅ Two players in the van: `Tools/lan.sh` now starts with the host driving and the client riding along; the client
  prints `VAN SYNC OK` (its van, the server's van and its own seat agree; gap 0.00 m). Fixed on the way: the server took
  the driver's pose but never sent it on, so the van would have jumped back home for everyone else once the driver got out.
* ✅ Fixed: the shop's driveway was blocked (the street sign, a bench, a lamp and the store signpost were in the van's
  turning circle); speech bubbles scale with distance and fade right in front of the camera; shelf price tags sat behind
  the shelf lip.
* Regression on 2026-12-17 after the town work: `town`, `play`, `shop`, `saveload`, `progression`, `tools`, `selltank`,
  `caught`, `perks`, `workshop`, `fishbay`, `setup`, `night`, `pad`, `lighting`, `fishlife`, `cleanfeel`, `ui` (1440p),
  `lan.sh` (sums identical + VAN SYNC OK), `lan4.sh` (a, b, c MATCH), `hostquit.sh`: all pass.
* 🟡 Traffic and pedestrians differ slightly between peers (they're per-client ambience). Driving feel (speed, steering,
  drift) needs tuning by hand. Two PCs on a real network not tested yet.

### Town round 2 (owner feedback 2026-12-17: "the car gets stuck as soon as the tanks behind get clipped into cars", "the city should be built more like a city, not in the length but with crossroads, curves and such", "custom tanks should not have limits on the size directly, quite some freedom as well as unusual shapes")

Verified on 2026-12-17: `-tf_test town` (TOWN OK, t01..t22: 20 cars, 100 junction turns in the run, clipped-trailer check),
the new `-tf_test shapes` (SHAPES OK, z01..z06 + zs0..zs7) and the regression run below.

* ✅ **Van never locks up** (`VanDrive.Blocked`): a move is refused only if it pushes the van or the trailer *deeper* into
  something (`Physics.ComputePenetration` with two trigger proxies on the ViewModel layer). A car that drove into the
  trailer, or anything the van spawned against, no longer pins it: driving away is always allowed. Traffic now also
  brakes for three points along the trailer (`VanDrive.TrailerPoint`). Test: a box is dropped over the trailer, the van
  must drive out (10.8 m in the run), then reversing into a box behind must still stop it (0.64 m).
* ✅ **The town is a real street grid** (`Game/Places/RoadNet.cs` + `Game/Places/Town.cs`), about 320 × 165 m: Main Street crossed by
  six avenues, two crossings with **traffic lights** (poles with arms, lit lenses switched by `RoadNet.LightState`, 22 s
  cycle with amber), **T-junctions** with give-way lines where the avenues meet the ring, a **roundabout** with the fish
  statue, and a **ring road with rounded corners, an S-bend in the east and a bump round the north park**. Junction
  patches get zebra crossings, stop lines, kerbs and corner sidewalks. Lots along every road fill themselves
  (`Buildings`: 34 shops, 30 of them with fish-pun names and signs, apartment blocks, houses with paths, mailboxes, hedges
  and cars; footprints never overlap roads or each other), then back-garden trees, a forest belt and hills. Street
  furniture follows the roads: lamps on alternating sides, hydrants, bins, bollards, street trees, 3 bus stops, give-way
  signs at side roads, billboards by the ring. The shop, park, three stores, Mega Mart and gas station keep their places.
* ✅ **Traffic drives the network** (`TownView`): 20 cars follow lanes (right-hand traffic) to the stop line, pick a way
  on (never a U-turn), turn on Bezier paths (arcs round the roundabout), stop at red, go on amber only when too close to
  stop, give way to cars on the roundabout and on the main road at T-junctions, keep their distance, slow for junctions,
  squeeze through a jam after 5 s. Pedestrians (26) walk the sidewalks of the whole grid, a third near the shop.
* ✅ **Custom tanks: free sizes and shapes** (`Art/Tanks/TankShape.cs`, `UI/Menus/TankBuilderUI.cs`): sliders in 5 cm steps,
  width 30–600 cm, height 25–250 cm, depth 25–300 cm (no level gate). Eight shapes: Classic, Bow Front, Round,
  Hexagon, Octagon, Capsule, Diamond, Triangle. The glass, frame rails, stand, water body and backdrop follow the
  outline; bent glass is one pane whose dirt is "unrolled" along its length (`DirtSurface.mapper`), so sponges and
  scrapers work on curves. Price by litres × frame × shape, build time by litres (30–150 s), a fun size label
  ("Is that a swimming pool?") and a warning for huge footprints; the bay shows a scale model for big tanks.
  Unpacking checks the real footprint against the room. Saves keep old tanks (v1 packed specs still decode).
* Regression on 2026-12-17 after round 2: `town`, `shapes`, `play`, `shop`, `saveload`, `workshop`, `selltank`, `setup`,
  `tools`, `caught`, `lan.sh` (VAN SYNC OK, sums identical), `lan4.sh` (a, b, c MATCH): all pass. One `lan.sh` run had a
  different pane-0 sum on the client: the host prints its sums before the client's last strokes arrive (test timing); the
  rerun was identical.
* 🟡 Not looked at by hand yet: driving through the new junctions with the van at speed (kerbs are flat, lamps and
  signs are solid), traffic at the roundabout during rush (cars squeeze through after 5 s if jammed).

### Owner feedback round 3 (2026-12-17: "the outlines flicker", "a shrink gun: shoot a player, carry them, put them in the tank, they clean it from inside and swim, remove snails and rock that grows over time, also in single player", "repairs not by a repair service but by working at the table in the shop: lay a device out in parts, clean them, sort out and replace defective ones, put it back together", "a stone tank's walls should really stick out like a rock face")
* ✅ **Outline flicker.** The outline pass now only draws an edge where the depth or normal jump holds over two pixels in the
  same direction (`Held()`), so thin road markings, zebra stripes and kerb joints no longer pop in and out; normal edges fade
  out sooner than depth edges; SMAA (Medium / High by quality) replaces FXAA. Measured with `-tf_test outline` + `Tools/flicker.py`
  (pixels flipping per 4 mm camera step): 0.58 % → 0.32 %. The **Outline** option did nothing before (the shader never read
  `_TF_OutlineOn`): now `_TF_OutlineOff`.
* ✅ **Rock wall backdrops.** Backdrop 2 ("Stone") builds a faceted 3D rock face (`TankView.BuildRockWall`): boulders, ledges,
  cracks, moss on the tops, a jagged top line, slate / sandstone / basalt by seed. It follows bent back panes (round, bow, …)
  and sticks up to 30 cm into the tank; fish swim in front of it (`backInset` shrinks the swim bounds). The back glass grows no
  algae behind it. Clean fresh / salt water is clearer (alpha 0.42 deep) so the rocks keep their colour. Checked in `shapes`
  (z07–z09).
* ✅ **Repair bench** (`Game/Bench.cs`, `Game/World/WorldBench.cs`, `Gameplay/Views/BenchView.cs`, `Gameplay/Tools/ToolsBench.cs`, `Art/Props/BenchArt.cs`).
  Put any equipment on the shop's repair bench ([E]); the view leans over the mat and the mouse moves your hand.
  [Hold LMB] on the device unscrews its pieces one by one (lid, tube, seal, sponge, impeller, motor …; 5–7 per device, five
  device layouts), they fly onto the mat. [Hold LMB] + rub scrubs a piece; the gunk shrinks blob by blob. Once clean, the
  bad pieces show it: cracks, scorch marks with smoke, torn rubber, sparking electrics, and the label says what's wrong.
  [RMB] throws a piece into the scrap bin, [LMB] on the glowing "+" pad fits a new one from a Spare Parts Kit (one kit per
  device). [LMB] puts the clean pieces back on in order (the next one glows). A bad piece put back in fails the power test:
  BZZZT, smoke, and the lot bursts back onto the mat. A working device gets a "service" (comes back spotless). Co-op: everyone
  can work at the bench at once. Server-validated (`Cmd.Bench` 61, `Op.Bench` 39, in the snapshot). Test: `-tf_test bench`
  (filter, heater, light, air pump, a service): BENCH OK; `shop` repairs its broken filter this way.
* ✅ Sparky's **repair service is gone**: the desk is now a parts counter selling Spare Parts Kits. The old timing minigame
  is removed.
* ✅ **Shrink ray + tiny diver** (`Game/World/WorldTiny.cs`, `Gameplay/Tools/ToolsShrink.cs`, `Art/Tools/ShrinkBeam.cs`, `Art/Tanks/GrowthView.cs`,
  tiny modes in `PlayerController`, scaling in `NetPlayer`). New tool 9 "Shrink Ray" (retro ray gun, everyone has it).
  [LMB] zaps another player down to 7 % size (zap again to undo; a tiny player can also [Hold R] to grow back). [E] picks a
  tiny player up (they sit on your palm and see the world from there), [E] at a tank with water drops them in, [G] puts
  them down. In the tank the tiny player **swims** in 3D ([W/S] [A/D] + mouse, [Space] up, [Ctrl] down, a little inertia,
  bubbles, teal underwater tint), scrubs the inner glass, decor and gravel with [Hold LMB], **pulls snails** off (0.5 s,
  they stretch and tumble away) and **chips lime crust** (bigger lumps take longer, crumbs fly), and climbs out at the
  surface with [E] (lands beside the tank, never inside another player). **Solo:** [RMB] with the ray at a tank shrinks
  yourself and dives in. Snails and crust (`Op.Growth` 41) **grow over time** in shop tanks (one every ~45–85 s per tank
  now and then, more overnight, caps 6 snails / 8 crust per tank, crust lumps also grow bigger), neglected job tanks come
  with some ($6 per snail, $4 per crust at a job). Saved with the shop (format 5). The tank card lists them. Server rules:
  `Cmd.Tiny` 62 (zap needs the ray in hand and ≤ 16 m, pick up ≤ 3 m with free hands, dive / drop needs water and to be
  near the tank, removal ≤ 35 cm from the lump), `Op.Tiny` 40, both in the snapshot; tiny players can't hold props or hoses,
  their capsule is off (they never block aiming at the tank they swim in). Tests: `-tf_test shrink` (solo: dive, 2 snails
  + 2 crust removed, inner glass scrubbed, climb out, growth, save/load: SHRINK OK) and `Tools/shrinklan.sh` (host zaps,
  picks up, drops into a tank; the client clears it and climbs out: SHRINKLAN OK + SHRINKJOIN OK).

### Owner feedback round 4 (2026-12-17: "I can't use my tools in the tank", "make it look like you're under water", "are there swim animations?", "add assets from the Pandazole Nature Environment pack: corals, minerals, crystals, rocks, shells")

* ✅ **Tools in the tank.** A tiny diver keeps the cleaning tools: Hands, Sponge, Magnet Scraper, Algae Brush and Gravel
  Vac (`PlayerTools.TinyToolOk`; the hotbar shows only those, [1–5] / wheel switch). Each works its own way at tiny size
  (`TinyStats`): sponge = wide wipe on glass and decor but slides off snails and crust; scraper = strongest on glass and
  chips crust twice as fast as hands; brush = glass, decor and gravel, good on both growths; gravel vac = gravel only and
  sucks snails up. Tool tiers scale the strength. The view model shows the tool (scaled with the player) and rubs in
  small circles while working; the scrub / vac loop sounds play.
* ✅ **Underwater look** (`Art/Tanks/Underwater.cs`, `Resources/Shaders/TF_Underwater.shader`). A full-screen pass added to the
  URP renderer **at runtime** (the renderer asset in the repo is unchanged; the editor removes it again on exit) and
  switched on only while the local player is under water in a tank. Worked out in tank space (world→tank matrix + water
  box): depth fog only over the in-water part of each view ray, coloured from that tank's water (fresh teal, salt blue,
  murky green, dark when the LED and room light are off), Voronoi **caustics** on everything that faces up, **light
  shafts** marched from the surface, the **surface from below** (Snell's window inside ~49°, a silvery mirror outside
  it, a bright rim), the room seen through the glass tinted, a gentle wobble and darker corners. Plus drifting specks
  around the camera and a low-pass filter on all sound (800 Hz). Bug fix on the way: the swim bounds kept the diver out
  of the front instead of the rock wall at the back.
* ✅ **Swim animations.** First person: breaststroke with both arms (a mirrored left arm appears), a little surge and a
  puff of bubbles per stroke, sculling circles while treading water (`PlayerController.StrokePhase / StrokeAmt`,
  `ViewModel.SwimStroke`). Third person: `CharRig.swim` = front crawl (arms wheel round, body rolls, flutter kick) when
  moving, sculling + eggbeater legs when not; `NetPlayer` lies the rig forward around the hips. `ArmRig` now scales with
  a shrunk player.
* ✅ **13 new decor items** (end of `ItemDB`, `PM.Geode … PM.WhaleBones`, procedural in `PropArt`): Amethyst Geode,
  Crystal Cluster (glowing tips), Quartz Spire, Ore Rock (gold, malachite, ruby and sapphire points), Giant Clam (blue
  mantle, pearl), Conch Shell, Scallop Shells, Starfish, Table Coral and Tube Coral (salt water), Basalt Columns, Mossy
  Boulder, Whale Bones. AquaMart lists them by level. Test: `-tf_test decor` (de01..de06: DECOR OK).
* ✅ **Pandazole pack (optional, local only).** The pack is free but under the Asset Store EULA, so it never goes into
  this public repo (git-ignored). In the editor: get it in Package Manager → My Assets, then **Tank Flippers → Import
  Pandazole Decor** (`Scripts/Editor/TFPandazole.cs`) bakes matching corals, crystals, gem nodes, rocks and bones into
  vertex-coloured meshes in `Resources/Pandazole/` (also git-ignored); `PropArt.Get` uses them for those models. Each
  baked mesh is fitted to the procedural model's exact bounds, so colliders and prop dirt match players without the pack.
  Done on the owner's PC with the real pack (`Assets/Pandazole_Ultimate_Pack`): its prefabs are named by family
  (`Coral_`, `Jem_`, `MineralNode_`, `HardRock_`, `SoftRock_`, `Bones_`, `Skull_`), so the importer picks, per model, the
  prefab of the right family whose proportions are closest (least stretch, turned 90° if that fits better). 15 models
  come from the pack; the geode, shells and starfish have no counterpart and stay procedural.
* ✅ **7 more decor items** for more of the pack: Plate Coral, Finger Coral (salt), Gem Node, Crystal Shard, Copper Node,
  Sandstone Rock, Beast Skull. Without the pack they are recoloured versions of the procedural models.
* Tests: `shrink` now also checks the tools in the tank, swimming and the underwater pass (on in the tank, off after
  climbing out); `chars` adds swim shots (ch7, ch8); regression `saveload`, `shop`, `workshop`, `tools`,
  `Tools/shrinklan.sh` all OK.

### Owner feedback round 5 (2026-12-17: "include my asset packs and stylise them so they fit perfectly": the Vehicle Toon Pack (attached), the nature pack (fill the map, delete the old nature), a small ocean pack with a ship for tank decor)
* ✅ **One baker for all packs.** **Tank Flippers → Import Asset Packs** (`Scripts/Editor/TFPackArt.cs`, batch:
  `Tools/build.sh TF.TFPackArt.Import`) turns every model into a plain mesh with the texture colour under each corner
  baked into its vertex colour (palette textures: one sample per triangle), a touch more saturation, one vertex per
  corner. So the models use the game's own toon material and outline and look like everything else. Output:
  `Resources/PackArt/{Cars,Nature,Ocean,Props}` (git-ignored like the packs: Asset Store EULA). It also runs the
  Pandazole decor importer. Runtime access: `Art/Kit/PackArt.cs` (`Get`, `Family`, `Pick`, `Cars`), `Art/Places/NatureArt.cs`.
* ✅ **Cars (Vehicle Toon Pack, 13 vehicles).** Scaled as one set (the median car 1.9 m wide, a bit longer, wheels stay
  round), front = +z found from the wheel names, each wheel baked on its own (`cars.txt` lists sizes and wheel centres).
  Traffic (`TownView`) rolls the wheels with the distance driven and steers the front ones into bends. Plain cars
  (01, 02, 04, 08) get the town's paint colours (`PackArt.Painted` swaps the body paint, shading kept); taxi, ambulance,
  fire engine, school bus, police car, ice cream van and food truck keep their livery and show up about one time in six.
  Both buses (8.5 m, 12.8 m) are too long for the lanes and stay out.
* ✅ **Nature (Pandazole).** Hand-picked sets (`NatureArt`): broadleaf / birch / poplar and pines for streets and
  yards, big pines and broadleaves for the belt round the town, golden autumn trees instead of the maples, palms by
  Reef & Ripple, a weeping willow and an umbrella tree in Guppy Park. Flower beds, planters and pots get pack flowers
  (auto-picked: coloured petals, capped in height), lawns get pack grass clumps instead of the unlit blades. New
  `Town.Undergrowth`: ~650 bushes with flowers round them, ~4200 grass clumps and wildflowers in the gaps between lots,
  mushrooms and ferns under the trees, thickets, logs and stumps in the belt (decoration, no colliders). Trees are now
  separate from their crown for collisions (`TreeObj`: trunk collider only). The job locations get the same trees,
  flowers and lawns through `Locations.Tree / Maple / FlowerBed / Tufts`.
* ✅ **Same layout with or without the packs.** Every tree, flower bed, lawn and parked car takes exactly one number
  from the shared seed and works from its own `Random`, so a co-op partner without the packs gets the same houses,
  roads and colliders (only the looks differ). `Tools/lan.sh`: identical sums, VAN SYNC OK.
* ✅ **Ocean pack (ship decor):** imported and baked on 2026-12-18, see round 6. (Earlier note:) not on this PC yet. The baker is
  ready: it finds ocean / ship / pirate prefabs, shrinks every model to tank size (≤ 0.32 m, gallery `Ocean_*`) and fits
  the biggest ship evenly into the Pirate Shipwreck's box (also chest → Treasure Chest, lighthouse, diver), so it fits
  the tank and matches the procedural model's colliders. To do: download it (Package Manager → My Assets), import, run
  the baker, then check it with `-tf_test packs` (gp09) and `decor`.
* Tests: new `-tf_test packs` (gallery of every baked model, row by row, on a stage above the town: gp01..gp09,
  PACKS OK); `town` TOWN OK (traffic 20 cars, 100+ turns); `tour` (job locations with pack trees and flowers);
  `saveload` OK; `Tools/lan.sh` OK.

### Owner feedback round 6 (2026-12-18: "add the asset packs properly (Vehicle Toon Pack, Ocean Assets)", "the swimming player flies through the air and doesn't stay in the tank", "give him his own tools: a mini drill, or at first a pickaxe to hack pieces off the lime stones", "the cleaning tools' area is far too big inside the tank and they don't sit on the glass", "cars drive through other cars", "the bucket should always spawn at the van", "the jobs happen in another world: expand the world so the jobs are in the town itself, drive there or quick travel")
* ✅ **Packs bake themselves.** `TFPackArt` runs on editor load (`[InitializeOnLoadMethod]`) whenever the packs on disk
  differ from the last bake (`PackArt/bake.txt` stamp: version + which packs exist), with a progress bar and no dialogs.
  A fresh clone with the packs imported just works. `.gitignore` also covers `Assets/Atomic Realm*` (Ocean Assets, EULA).
* ✅ **Ocean Assets → 10 new decor items** (end of `ItemDB`, procedural fallbacks in `PropArt` for players without the
  pack): Pirate Ship, Yellow Submarine, Sea Mine, Underwater Base, Old Sea Chest, Sunken Rowboat, Buoy, Reef Coral,
  Coral Sprig, Sea Grass. The crashed ship, chest and anemone now replace the Shipwreck / Treasure Chest / Anemone
  models (fitted into their boxes). Sizes 12–32 cm so they fit a tank. `-tf_test decor -tf_page 1`: DECOR OK (oc01..oc06).
* ✅ **Tiny divers stay in the water.** Remote swimmers were posed around an unscaled pivot (0.95 m up, 0.9 m back), so
  on other screens a 7 cm diver hovered above the tank. Fixed in `NetPlayer`; the shrink test also pushes the diver
  out of the glass from the side, the top and the front and checks they're clamped back inside.
* ✅ **Pickaxe and Mini Drill.** Tool 6 for divers (`ToolId.Pickaxe`): hold LMB at lime crust to swing, each hit knocks a
  chunk off (flying rock bits that sink, camera shake, clack); the crust shrinks with the damage until it's gone. The
  **Mini Drill** (AquaMart tool upgrade, level 2) grinds crust away continuously with dust and a whine. Other tools on
  crust say to use the pickaxe. Shrink test: crusts removed with the pickaxe in ~1–2 s, the drill clears one too.
* ✅ **Diver tools are hand-sized and touch the glass.** Inside a tank the sponge, scraper, brush and vac are the real
  world tools scaled to the diver (`WorldTool.SetScale`), posed on the surface with the arm reaching to them, on every
  screen; their cleaning radius is 6–13 mm (was several cm) and the reach is about an arm.
* ✅ **Traffic never overlaps.** Before each step a car checks its footprint against every car ahead and the van +
  trailer (oriented boxes); cars that start inside each other are spread out; a car stuck in a jam for 6 s leaves where
  nobody sees it and comes back on a free lane (no more ghosting through). Town test: 0 overlaps over the run.
* ✅ **Bucket at the van.** At every job (and the shop, if it's missing) the fish bucket stands beside the van on the
  side without the hose reels (`WorldServer.BucketSpot`, falls back to other sides if something's there).
* ✅ **Jobs in the town (Harbour Heights).** The 13 day jobs have real addresses: two avenues lead south from the ring
  road to Harbour Road (houses both sides) and Coast Road along a new seafront (sand, rocks, jetties, boats, the sea).
  At the shop every client's house stands on its lot (built by its own job builder as scenery). Accept a job, get in
  the van, follow the beacon (a tall light with the client's name and the distance) and pull into their driveway: the
  job loads around you with the whole town still there. Drive back into the shop's driveway to finish (or use the
  phone / van [E], which still quick-travel). Night jobs (lake, heist) stay out of town. Each load builds the town
  (~1.4 s). Phone and HUD show the address. `-tf_test jobtown -tf_loc N`: JOBTOWN OK (Edna, lighthouse).
* Tests this round: `jobtown` (new), `tour` 1–13 (all load in town), `town`, `play`, `pond`, `shrink`, `decor`,
  `saveload` all OK.

### Stray glass in the shop (owner report 2026-12-18: "thin little glass panels flying around everywhere")
* ✅ Fixed: the window panes (and their invisible colliders) of every job house in the town were placed with world
  coordinates taken from the house's own layout, so all 26 of them piled up round the shop as thin see-through
  slivers, and you could bump into them. They now sit in their own house's windows.
* Test: new `-tf_test windows` checks that every pane lies on its own room (fails with the old code, WINDOWS OK now).

### Carrying with real hands (owner request 2026-12-18: "normalise the hand movement: a box with 2 hands, a bucket with 1 hand, and the hand grips the items correctly")
* ✅ **Three carry styles** (`Gameplay/Player/Carry.cs`), picked per item from its measured shape: **two hands** for boxes, tank
  boxes and anything wider than 34 cm, taller than 42 cm or bulky (palms flat on the two sides that run across your
  view, near your side, thumbs over the top edge); **one fist round the handle** for the fish bucket (the bail's grip),
  the cleaning-table suitcase, gravel sacks (the tied neck) and fish bags (the knot); **the cupped palm** for small
  decor, plants and gear, fingers curling up its sides (tighter round small things).
* ✅ **Hands on the real surface.** The palm spot under an item and the two side grips are found with rays against the
  item's mesh, not its bounding box: a drip filter rests on its body, not on its intake tube; an irregular ornament is
  held where it actually is.
* ✅ **First person:** two new world-space arms (real depth, not drawn over the item) reach from the shoulders to the
  grips on the item as it is right now; it trails the hold pose a little, so it has weight and the hands never let go.
  Picking something up, the arms reach towards it as it flies into them. Looking down, the shoulders stay out of view.
* ✅ **Hanging things swing:** a pendulum on the bucket / case / sack / fish bag; turn or walk briskly and it lags
  behind, swings and settles.
* ✅ **Other players** carry the same way: both arms forward round a box, the bucket or case hanging at their side, small
  things held out on a flat hand (`Carry.ThirdPerson`, both rig arms aimed, open or closed hand meshes). Your own
  shadow carries too.
* Fixed on the way: the cleaning-table suitcase's handle arced down into the case (invisible); it now arcs up.
* Tests: new `-tf_test carry` (9 items, first person + outside view, contact gaps < 3 cm, bucket swing): CARRY OK;
  `shop`, `workshop`, `play`, `Tools/lan.sh` OK.

### The street crew (owner request 2026-12-23: "here is a moodboard for chars, derive 4 more from it that fit the game, the concept and the style")
* ✅ Four more playable characters (`Art/Characters/HeroesStreet.cs`, ids 8–11). From the owner's moodboard come the mood, the fashion and the
  silhouettes (streetwear, baggy trousers, huge shoes, animal heads, bored faces); the characters themselves are our own:
  * **Spike Urchin:** a street urchin, literally. Spines that stand on end when he is startled, a doughnut and a parking ticket stuck
    in them, a skateboard on his back, one fang.
  * **Dusa Drift:** a jellyfish with a bell for a bowl cut, tentacle hair over one eye, a cropped puffer jacket, cargo trousers.
  * **Duke Quackers:** a rubber duck in a tracksuit, foam quiff, the bath plug on a gold chain, chews a cotton bud, slippers.
  * **Lou Lantern:** a deep-sea detective. Trench coat, fedora, his own lamp, an underbite that opens, a crab partner in the pocket.
* ✅ New in the kit: beaks and jaws that open per expression (`Face.own`), baggy trousers, chunky sneakers, hair strands.
* ✅ Character select has twelve portraits (three rows) and shrinks to fit ultra-wide screens and a big UI scale. The title
  screen is a crew photo: the tall ones behind, the short ones in the middle, three on the floor.
* ✅ Fixed for everybody (NPCs too): belts and hems had a gap one could look into; swimmers rolled about their feet, so the
  legs came out through the side of a coat.
* The network version is now `TF-1.0.5`: everybody needs the same build to play together.
* Checked with the new four: `heroes`, `pick` (also 3440×1440), `title` (also 3840×1440), `chars`, `play`, `carry`, `arms`, `faces`, `shrink`,
  `ride`, `ui` (1440p), `lan.sh`, `lan4.sh` and Play in the editor (twice in a row).

### Nobody spawned after an editor restart (found 2026-12-23 while testing the street crew)
* ✅ The two network prefabs were stored with the network hash 0. Right after a script change the editor works the hash out by itself, but
  an editor started without changes loaded the 0: Play Solo gave a shop without a player. The hashes are now in the
  files, and `NetPrefabs.EnsureHashes` checks them on every editor start and build.
* Checked: two editor starts in a row, two Plays each. Without the fix the second start fails, with it all pass. `lan.sh` OK.

### Eight heroes (owner request 2026-12-22: "rework the models so they fit the game better, keep the chars goofy, and make 4 more so there is more choice with 4 players")
* ✅ The four old players are rebuilt from scratch in a chunky cartoon style of their own (`Art/Characters/HeroArt.cs` = the kit,
  `Art/Characters/Heroes.cs` = one builder per character, `Art/Characters/HeroRig.cs` = moving parts). The names, order and ideas are the old ones:
  * **Finn Waddle:** lanky surfer, slouchy beanie, zinc on the nose, socks in sandals.
  * **Coral Reyes:** punk diver with a coral mohawk, mask on the forehead, air tank, flippers.
  * **Gus "Barnacle" Bob:** a barrel in an oilskin, huge beard, a pipe that blows bubbles, barnacles on his hat.
  * **B.L.U.B.:** butler robot; the head is a fishbowl and the goldfish with the bowler hat is the pilot. The face is on the chest screen.
* ✅ Four new ones: **Axel Lotl** (axolotl in a hoodie), **Kevin the Shark** (a nerd in a shark suit, please ignore the zipper),
  **Major Bubbles** (tank ornament in a brass helmet that climbed out, price tag still on), **Olga Eightarms** (octopus
  cleaning lady, four spare arms full of cleaning kit).
* ✅ They are alive: spring bones on hair, gills, tails, fins and tentacles, blinking and wandering eyes, six expressions
  each, their own walk (waddle, lean, step rate), squash and stretch. Waving, dancing and high fives make them laugh.
* ✅ First-person arms, carried things, the hand icon and tool hands use the character's own hands and sleeves
  (yellow rubber gloves for Olga, metal for B.L.U.B.).
* ✅ Character select: eight 3D portraits, the chosen one walks to the front, waves and dances. The title screen shows the whole
  crew. The Crew app shows portraits. A default name follows the character you pick; a typed name stays.
* ✅ Fixed on the way: left hands were drawn inside out (NPCs too); sitting left the legs at hip height.
* Checked: `heroes`, `pick`, `title`, `chars`, `play`, `carry`, `arms`, `faces`, `shrink`, `ride`, `ui`, `lan.sh`, `lan4.sh` (with new
  characters) and Play in the editor.
* ✅ Customers and passers-by kept the older, more realistic heads until 2026-12-25 (see "Everybody else, reworked").

### Empty world in the editor (owner report 2026-12-22: "I load in, press play solo, should spawn, and nothing happens")
* ✅ **The world never loaded in the editor.** `World` created a `MaterialPropertyBlock` in a field initializer. The editor
  forbids that and stops the constructor half way, so every field after it stayed null (thousands of errors per second, only
  sky on screen). Built games allow it, which is why no automated test saw it. It's now made on first use.
* ✅ **Second Play after Stop stayed empty too.** The project entered Play without reloading the scripts, so the static caches
  held destroyed textures from the first run. Scripts now reload on Play (`TFPlayModeReload` in `TFSetup.cs` keeps it set).
* Checked in the editor's Play mode in a copy of the project: new game, an existing save, and a second Play: no errors.
  Saves were not damaged.

### Owner round 10 (2026-12-22: "the terrain doesn't quite work, houses are partly crooked and don't fit", "the zoo is not a real zoo", "doors are broken and streets don't quite join")
* ✅ **Buildings fit the land** (`Game/Places/Lots.cs`). The town is planned plot by plot before anything is built: each spot tries a
  shop or flats where the street is level enough, else a house; the plot gets its own level pad in the relief, neighbours on
  one level share a terrace, and height differences are taken up by step walls. The `look` test measures every plot: of 173
  buildings 85 stood crooked, sank in or hung over; now 0 of 123.
* ✅ **Streets join** (`Game/Places/Junctions.cs`): crossings and the roundabout are drawn from the real ends of the roads that meet
  there (width, height, direction), so there are no gaps, steps or overlaps; kerbs and sidewalks run round the corners.
* ✅ **Doors work** (`Gameplay/Views/AutoDoor.cs`): the flat leaf glued over every doorway is gone. A real door hangs in each one and
  swings away from whoever comes (barns and wide shop fronts slide), then shuts again. No collider, so nobody gets stuck.
  The heist villa keeps its lockable doors.
* ✅ **Wildwood Zoo** (loc 17; `Game/Places/Zoo.cs`, `Art/Animals/ZooArt.cs`, `Gameplay/Views/ZooView.cs`): a 60 × 87 m zoo with a gate (rock towers,
  golden lions), ticket huts, a promenade with a topiary elephant, a ring path, snack stands, a map, signposts and info
  boards. Nine enclosures with 64 animals of 12 kinds: elephants, giraffes and zebras, flamingos, penguins (pool behind
  glass, ice floe, slide), monkeys (climbing frame, tyre swing), meerkats and giant tortoises, lions, pandas, hippos, plus
  macaws at the door. They graze, wade, swim, climb, come to the fence when you stand there; the elephant sprays, the lion
  roars. The four tanks are still in the Rainforest House in the middle. 16 visitors walk the whole zoo.
* Tests (new): `look` (every plot, joint, crossing and door in the town) and `zoo` (portraits, a look into every pen, animals
  stay in, players stay out, every path is free). `houses` waits longer for a resident who stands and watches first.
* Needs a human at the controls: whether the animals feel lively enough, the walk from the van to the tanks (about 30 m).

### Owner round 9 (2026-12-22, built on `claude/fervent-ritchie-z94dq5`, on `main` since the same day: "the town should spread over the terrain, on hilly ground or raised flat areas", "Sea Life should be a big adventure park with several really gigantic tanks, not just one big tank")
* ✅ **The town stands on a mountainside** (`Game/Places/Relief.cs`). Main Street with the shop is a middle terrace at height 0; the
  avenues climb to West / East Street (+5 m), North Street (+10…14 m) and **Hillcrest**, a row of plateaus at +23 and +28 m
  under the forest hill, and drop to South Street (−8 m), Harbour Heights (−21 m) and Coast Road by the sea (−36 m): 64 m
  between the top and the bottom street. Roads carry their own height profile (ramps, level crossings), houses stand on
  plinths and terraces with retaining walls, job lots and stores are level pads, the sea lies below the coast road. The van
  pitches and rolls on slopes and pulls up them, traffic, pedestrians, beacons, parcels and hoses follow the ground.
* ✅ **Sea Life Bay Ocean Park** (replaced on 2027-01-01 by the cave in the mountain, this code is gone; loc 18): a gate with lighthouses, a plaza with a
  whale fountain, a Ferris wheel, a carousel, kiosks and palms, and five giant tanks among nine:
  * **The Big Blue**, 36 × 11 × 14 m (5,400 m³): whale shark, mantas, hammerhead, turtles, two bait balls; a dark hall with
    jellyfish columns, a gallery all round the rim, a stair tower and a glass **lift** (`Cmd.Lift`, `Op.Lift`).
  * **Shark Tunnel West and East**, 24 × 7 × 7 m each, with a glass vault between them and sharks overhead.
  * **Kelp Cathedral**, a 12 m tall round tower with a spiral ramp to a ring deck.
  * **Splash Arena**, 22 × 6 × 11 m, with a grandstand, a cheering crowd and jumping dolphins.
  * Four ordinary show tanks (seahorses, clownfish, eels, a touch pool).
* ✅ **Giant tanks are cleaned at full size.** Every job names today's tank (the others are clean show tanks). Sponge, magnet
  scraper and washer reach up on a long pole from outside; for the inside you go up to the gallery and [E] dive in (or just
  jump), swim, scrub, vacuum, pick snails, and [E] climb out at the rim. Fish in there are as big as the tank deserves.
* ✅ **The cloud session's rounds 7 and 8 have now run in Unity.** Found and fixed: the crack between the leaves of a double
  door swallowed the aim ray (the villa's front door couldn't be picked or kicked from the middle); the ocean pack's treasure
  chest never opened visibly (its lid is now split off and hinged); in co-op the van stood still on everybody else's screen
  while the driver drove (van and driver's seat were each placed from the other: the van now follows `NetPlayer.NetPos`). Test-only faults fixed: `shrink` and `ride` dropped the
  diver onto the lamp bar, `houses` counted brushing a door frame as stuck, `night` looked for a fish by an id that changes on
  the way home, `windows` and `night` never quit.
* Tests (new): `park` (`-tf_shots 1` = pictures only) and `TF_MODE=park Tools/lan.sh` (two players: lift, dive, pole tools).
* Needs a human at the controls: how long a giant tank takes to clean, how steep streets feel in the van, the lift in co-op.

### Vivariums (owner request 2026-12-24: "now vivariums: research which animals live together in them, same principle, model them in Blender with the MCP, the decor too, and fill water in where it belongs")
Research with sources, who lives with whom, and the design: [`docs/VIVARIUMS.md`](docs/VIVARIUMS.md).
* ✅ **Land and water in one tank:** a bank of earth with a cut face behind the glass (leaves, earth, clay balls), a beach of pebbles or sand, and a pool with real water: four shores (in front, at the side, a brook, an island),
  fresh or brackish. Siphon, trailer hoses, bucket, net, murk and snails work on the pool like on any aquarium; the SALT hose makes it a mangrove lagoon.
* ✅ **15 animals of the shore in 14 more colours, five fish and a shrimp** (`v_*.py`): vampire crab, fiddler crab, mudskipper, fire-bellied toad and newt, water dragon, green basilisk, dwarf caiman, painted, map and musk turtle, mourning gecko, emerald tree boa; halfbeak, splash tetra, hatchetfish,
  chili rasbora, silver mono, cherry shrimp; and two from no book (Count Crabula, the Loch Mess). They walk into the water, swim, dive and climb out again; the basilisk runs across it, the boa hangs over its branch, the mudskipper goes on crutches.
* ✅ **Who gets along** (`Data/Community.cs`): from real care guides: who eats whom, who wants to be alone, climate, fresh or brackish. The tank card, the box in your hand and the phone say what is wrong. Three kinds or more, on land and in the
  water, all content = "a whole little world": XP, better offers, trophies.
* ✅ **28 pieces and two pumps** (`s_vivarium.py`, `p_gear.py`): waterfalls (the water runs while the pump does), mangroves, basking logs and stones, a turtle raft, lilies, giant pads, duckweed, cattails, papyrus, orchids.
* ✅ **Nine finished ones** (`Game/Scapes.cs`, 16 to 24): Crab Brook, Mangrove Lagoon, Amazon Bank, Mountain Brook, Turtle Pond, Toad Marsh, Basilisk Falls, Emerald Canopy, Poison Garden.
* ✅ **Jobs** from level 3 (clean one with everybody in it, from level 4 set one up from boxes), a letter from Juno, two on show at Scales & Tails, three ready-made ones in AquaMart, any size and shore at Glass Act.
* ✅ Older saves load (format unchanged); co-op version **TF-1.0.11**: every player needs the new build.
* Tests: `viv` (pics, shop, job, setup, store), `scape -tf_what job -tf_from 16`, and with two players `TF_MODE=viv Tools/lan.sh`. Run again after it, all OK: `scape` job, `terra` shop and job, `saveload`, `shop`, `zfight`, `hud`, `water`, `tanklife`, `play`, and copies of older saves.
* 🟡 Judged from still pictures and logs: how the animals' swimming and diving looks in motion needs a human eye.

### Voice chat (owner request 2026-12-25: "add voice chat for multiplayer and mic settings etc in the settings", "be sure that the sound quality is crisp and clean, I don't want any junk in my voice chat")
* ✅ **Talking:** hold [B] (any free key or a side mouse button), or an open microphone that only sends while you speak ([B] = microphone off / on). It uses the game's own connection: no account, no extra server, no package.
* ✅ **Crisp and clean:** 48 kHz with an own codec (about 45 to 110 kbit/s while somebody talks), noise suppression, even loudness, a limiter, faded beginnings and ends, lost packets covered. No radio effect, no beeps, no pitch gags. How it was measured: [`docs/VOICE.md`](docs/VOICE.md).
* ✅ **Options, Voice:** on / off, microphone, how to talk, key, microphone volume, noise suppression, even loudness, a test with a level meter that plays you back, volume of the others, how distance counts, lower music while somebody speaks.
* ✅ **On the screen:** chips next to the phone chip and marks round the name above the head show who talks. **Phone, Crew:** volume and mute per friend. Voices come from where people stand, always in both ears.
* Co-op version **TF-1.0.16**: every player needs the new build. Saves are unchanged.
* Tests: `voice` and `TF_MODE=voice Tools/lan.sh` with a made-up voice.
* ✅ Owner, same day: "there was no playback" in the microphone test. Weak points found (which one it was is not known yet): STOP threw the recording away, a quiet voice was never recorded, and with the master volume at 22 % it was hard to hear. Now START records everything, a pause
  or PLAY BACK plays it loud enough, and a line says what is wrong (quiet microphone, knob too far right). Voices follow the master volume only half the way. The first words of a quiet microphone are turned up much quicker.
  A microphone that is open but delivers nothing used to go unnoticed: it is opened in two other ways, then the game says so.
* 🟡 **Never tried with a real microphone** (tests must not listen to the owner's room) nor over the internet: Options, Voice, Microphone test is the quick check. A gamepad has no free button for talking: use the open microphone.

### Everybody else, reworked (owner, 2026-12-25: "rework all the NPCs")
* ✅ **27 people with a name**, each modelled in Blender after what they do: Grandma Edna with knitting needles in her bun and fish on her slippers, the student with two different shoes, Dr. Molar with a tooth for a
  quiff, the chef with a fish behind his apron, Lady Goldfinch with a goldfinch nesting in her hair, Professor Kraken with one tentacle for an arm, the farmer with a duck on her hat, the lighthouse keeper as a
  ghost, the loan shark (a shark), the ranger, the baroness, Mr. Moss, … The shopkeepers are six new people: Marina, Sparky, Volta, Crystal, Bruno and Juno; the dentist has a nurse and a receptionist.
* ✅ **52 passers-by** out of 16 bodies, 8 heads and 35 hairstyles, hats, beards and glasses, picked by hand so that none looks like a random mix (`Crowd`). Customers in the shop are the same on every PC (name + id).
  Four patients with a scarf round the cheek sit at the dentist's.
* ✅ **They move like cartoon people** (`NpcMotion`): twelve walks (shuffle, march, strut, sneak, waddle, glide, bounce, …) with feet that stay where they are put down, bending knees and elbows; hands find the hips, the
  pockets, the back, the chin. Standing around they look at their watch, scratch, shrug, flex, sip, push their glasses up, bow, laugh. Talking, phoning, working, being hit, soaked, slapped with a fish or furious: all new.
* ✅ **Living faces** like the players': eyes that wander and blink, eight expressions. Somebody who caught you stealing looks angry now.
* ✅ Cost: 16,000 triangles and 2 draw calls each (10 before), 0.6 s for all 83 (behind the title screen). `perf -tf_what places -tf_groups 1`, old people → new: the walkers cost 0.23 to 0.30 → 0.14 to 0.31 ms;
  whole pictures: hill 6.7 → 6.4, front of the shop 4.2 → 3.9, ring road 5.0 → 5.1, harbour road 5.3 → 5.2 ms. Loading a town takes as long as before.
* ✅ Found on the way: since the terrariums the prize fish of Villa Goldfinch (and the fish of the week in Reef & Ripple) could be a toad or a gecko, sitting in an aquarium. Now it is always a fish.
* Models: `Tools/blender/n_kit.py`, `n_cast.py`, `n_shops.py`, `n_people.py`, to look at in `people.blend`. Nothing changed on the wire: same co-op version **TF-1.0.15**, old saves load.
* Tests: `chars` (gallery, in parts), new `folk` (shopkeepers at their counters, walkers, shoppers); also run: `heroes`, `faces`, `town`, `heist`, `night`, `caught`, `care`, `tanklife`, `venues`, `houses` (all thirteen), `bugs2`, `play`, `saveload`, `loadtime`, `perf`, `lan.sh`.

### A bigger zoo with golf carts (owner, 2026-12-26: "make the zoo bigger and livelier, golf carts with 2 storage surfaces for items at the entrance where the car stops, small paved paths you can drive with the cart to the aquarium / terrarium / vivarium area, add more animals, and above all make it feel alive", "more spacious towards the back")
* ✅ **The grounds** (`Zoo.cs`, `ZooWays.cs`, `ZooFront.cs`, `ZooLake.cs`): 120 × 168 m instead of 60 × 87. The houses with the tanks stand about 75 m behind the gate, with a lake and its wooden bridge in front of them and three more big enclosures behind them.
  Coast Road, the beach and the sea moved 60 m south to make room; the ocean park and the other coast jobs keep their depth.
* ✅ **Golf carts** (`WorldCart.cs`, `CartDrive.cs`, `ToolsCart.cs`, `CartArt.cs`, model `z_cart.py`): four under a roof beside the van (zebra, giraffe, tiger, panda), two seats and **two decks** each, eight spots for things. [E] with something in your hands puts it on the deck you look at,
  empty hands take it off again, thrown things land on it. Loads ride along, lean into the curves and stay on. Every cart honks in its animal's language, flaps its ears and wags its tail. You see yourself at the wheel.
* ✅ **Cobbled lanes** (`OnZooPaving`): two cart gates with booms, down both sides, round the lake and the houses. Off the cobbles grass flies. Visitors step aside, the houses keep carts out, the booms keep the van out.
* ✅ **The area for your tanks** (`ZooHouses.cs`, `WorldZoo.cs`): the Rainforest House (aquariums), the new adobe **Terrarium House** and the new glass **Vivarium Dome** with a waterfall, lianas and butterflies. The job decides which one is yours (terrarium and vivarium jobs now come up at the zoo, too);
  signposts, the board and a beam of light show the way. The tanks of the other two are clean show tanks full of life: they are set up one piece at a time after you have arrived, so the trip takes hardly longer (2.0 s instead of 1.6 s).
* ✅ **Eleven new enclosures** (`ZooMore.cs`) with 13 new kinds of animals from Blender (`z_zoo.py`): petting farm, kangaroos with a joey, the sea lion show, capybaras in a hot spring, rhinos and ostriches, peacocks on the lawn, red pandas, the aviary, tigers in a temple ruin, goat mountain, bears at a brook. Now 171 animals.
* ✅ **Life everywhere** (`ZooLife.cs`, `ZooSky.cs`, `ZooMoves.cs`): the Skyride (a cable car for animals only), a keeper who drives round with fodder and stops for people, a food terrace, a carousel, swan boats, ducks in a row, butterflies, 30 visitors with new things to say.
* ✅ Found while testing: the carts stood so close that nobody fitted between them, and a rail behind them kept you from loading from the van's side.
* ✅ **Guests aren't thrown out while they join any more** (also found while testing, had nothing to do with the zoo): a guest's PC built the whole town after it had connected and stood still for up to 15 s, and after 12 s the host gave it up. Now the town is built first, in small steps ("Getting the town ready"), then the game connects.
* ✅ **Tests no longer throw anybody out of the game they are playing** (owner, 2026-12-26). Measured: although it has no window, Unity came to the front now and then when a test started, and let go of the mouse lock every time one ended.
  Tests and builds now run in a window station of their own, without a screen, a mouse or a keyboard (`Tools/quiet.cs`), and wait while a game is in front (`Tools/playing.ps1`).
* ✅ The Terrarium House got two loungers under a heat lamp and a dig site: half a dinosaur in a sandpit, waving with its short arm (`h_halls2.dig`).
* ✅ Seen from the town, all cabins of the Skyride hung inside each other in one spot (found by `zfight`). Now each has its place on the rope.
  The summit of goat mountain was built three times in one place: its grass flickered, and two goats could stand inside each other up there.
* ✅ **Dirt under the edge of a stone** (found by `scape -tf_what job`): in finished aquascapes leaves that lie flat under a neighbour's edge got dirty although nobody can see them, and in the Mountain Brook that nearly cost the "spotless" bonus.
  `Scapes.Seen` now looks from the height of a player's eyes and hides what somebody else's piece covers.
* ✅ Three tests measured the wrong thing and are corrected: `viv` (job) filled a show tank at the zoo, `perf -tf_what sight` stumbled over the show tanks while they were being set up, and `TF_MODE=scape Tools/lan.sh` still scrubbed decor from outside. `seq.sh` now shows every FAIL of a long test, not just those near the top.
* Tests: new `cart` (load both decks, drive to the house, unload) and `TF_MODE=cart Tools/lan.sh` (the guest joins late, sees the load, rides along), `zoo -tf_what homes` (the three houses, show tanks, feet on the ground). Checked again after it, all OK: zoo, venues, park, terrain, look, town, meadow, folk, title, loadtime, saveload, play, vet (all six), perf (places, sight 16-18), scape (job); at the zoo: rooms, houses, dress, jobtown, zfight, terra (job), viv (job); with two players: cart, plain, scape.
* Co-op version **TF-1.0.21**: every player needs the new build. Old saves load.
* Needs a human at the controls: how the cart feels to drive, whether the way to the houses is the right length.

### Empty halls and single rooms (owner, 2026-12-25: "if there are still jobs that have empty rooms or only one room, improve them")
* ✅ **Every job measured** (new test `rooms`: a floor plan of each room, how much of the floor is taken, the biggest empty circle). The homes, the dentist and the sushi bar were fine. Nine big halls were bare, twelve back rooms sparse,
  and the ocean park had only its two halls.
* ✅ **35 new models** (`Tools/blender/h_halls.py`, `h_halls2.py`), each with colliders that fit, so that people walk round them. Where they stand: `Game/Places/Halls.cs`.
  * Villa: a fountain with a golden fish, a laid table for six, a grand piano, a drinks cart, a wing chair. The same house at night (the heist) is furnished now, too.
  * Lab: the big tube with somebody in it, a lab bench, the robot shark on its trestles, a server that hums. Farm: three fry tubs, a sorting belt (small, medium, chonk), a forklift, a packing table, pallets.
  * Oceanarium: a touch pool, the round information desk, a souvenir tower, HMS Unsinkable. Lighthouse: the old lens, still glowing, a mended armchair, cargo with a gull on it, a chart table.
  * Splashtopia: the octopus slide, the giant duck, picnic tables under parasols, an ice cream cart, loungers. Manor: a real grand piano, a table for six, wing chairs. Zoo: a seat round a tree, the school class, whose-egg-is-this, souvenirs.
* ✅ **Sea Life Bay has rooms for the people who work there**: dive team, fish kitchen, control room and crew room beside the Big Blue, shark dentist and shark nursery at the end of the shark tunnel. The lobby got a desk, two kiosks, a submarine, a touch pool and tables.
* ✅ **Back rooms**: kitchen island, dressing table, wing chairs, linen shelf and lounger in the villa and the manor; more in the farm's office, the oceanarium's pump room, sick bay and divers' room, Splashtopia's showers and the tea room.
* ✅ The small rooms inside halls (`Cubby`: zoo, Sparky's, ocean park) have their own floor, their own paint on every wall and a skirting board. Before, one or two of their walls and the floor were those of the hall.
* ✅ **Before → after**, floor taken: villa 11 → 21 %, lab 10 → 19 %, farm 8 → 21 %, oceanarium 9 → 16 %, lighthouse 11 → 24 %, Splashtopia 10 → 22 %, manor 17 → 20 %, zoo 18 → 24 %, ocean park 30 / 36 → 35 / 39 %. No empty circle wider
  than 3 m from its middle in a hall (4.3 m in the ocean park, which is 52 m wide), 2 m in a small room.
* ✅ **Furniture in other houses isn't drawn from across the town** (`Bundle`: what stands in a room is `Detail.Near`): the view from the hill has 11.1 instead of 13.3 million triangles (6.9 ms a picture), the harbour road 9.6 instead of 10.4 (5.6 ms).
* ✅ Found on the way: leaves of the rainforest plants stuck through the wall into the keepers' kitchen (they lean against walls now); the small rooms had an open notch at their corners.
* Tests: `rooms`, `dress`, `houses` (1–13, 17), `venues`, `zoo`, `park`, `heist`, `night`, `play`, `setup` (dentist, farm), `windows`, `folk`, `zfight`, `loadtime`, `perf` (places, sight), `lan.sh` (job, park): OK. `setup -tf_loc N` now raises the level for N.
* Co-op version **TF-1.0.20**: every player needs the new build. Old saves load.

### Decoration and pictures (owner, 2026-12-25: "add more room decoration for the shop and rework old paintings and the like, also in the other rooms where you have jobs")
* ✅ **107 pieces for the shop** (AquaMart > Interior > Decoration, six pages): 59 paintings and posters, 5 rugs, 43 models from Blender (`q_decor.py`). They come in a box, are small in the hands, a frame shows where they fit (green / red and why), [Q/R] turns or tilts
  them, [Hold F] takes them down again, they can be sold for half the price. Nothing hangs over a door, a window, a sign or another piece; tanks and shelves respect what stands there.
* ✅ **Some do something:** the bass sings, the arcade machine plays, the globe spins, the cuckoo calls, the food machine drops pellets, somebody blinks inside the diving helmet, clocks show the real time, the mirror ball turns with the radio and throws its dots when the
  lights are off, whale, ship and lanterns sway. Co-op players see and hear the same.
* ✅ **Charm:** every different piece in the sales room counts; a nice shop brings customers up to 35 % sooner, and they talk about what they see. The Shop page of the phone shows it.
* ✅ **65 pictures** (`Tools/art`): the great masters and a wall of posters, retold with the game's own fish and people, painted by a script stroke by stroke (no downloads). One sheet, one material: 21 MB.
* ✅ **Every job's rooms are dressed** (`Game/Places/Dress.cs`): homes, dentist, sushi bar, villa, lab, farm, oceanarium, lighthouse, Splashtopia, pond houses, manor, zoo, park and all their back rooms. The old painted boxes, fish posters, rugs and statues are gone.
* A new game starts with a furnished shop; older saves get the same set once, as far as there is room.
* Co-op version **TF-1.0.19**: every player needs the new build.
* Tests: new `room` (`-tf_what gallery` = every piece), `dress` (every dressed wall) and `TF_MODE=room Tools/lan.sh` (two players, identical sums). Checked again after it: care, looks, move, selltank, saveload, sign, venues, zfight, houses, play, shop, workshop, loadtime, perf, ui, lan.
* Found by `zfight` on the way: the arcade machine's sides, the grandfather clock's arch and the monstera's pot had faces in one plane. Fixed in `q_decor.py`.

### Eight points from the owner's playtest (2026-12-25: "make removing the snails more interactive", "chests aren't cleanable 100 %", "the sucking hose needs some cool effects when squeezing it", "add a closing and open sign for the store", "fish swim through some objects", "some grounds aren't filled to the bottom of the tank", "the cars need to be reworked, the models are very obscure", "the corners of some tanks are see-through")
* ✅ **Cars** (`t_cars.py`, `CarArt`): four new models from Blender: a small one, a saloon, a pickup and a bus, with a face, real wheels, windows, doors, plates and twelve colours. Some have a job: taxi, police car, ice cream van, the surfers' bus,
  a pickup with a fish tank in the bed. They roll, steer and stand in every car park. The cars of the Asset Store pack are no longer used, so everybody sees the same town.
* ✅ **The sign by the shop's door** ([E], from inside or outside): OPEN = customers come in and buy, the first one within seconds. CLOSED = nobody comes, whoever is inside grumbles and goes, nothing sells overnight. A fish-shaped plaque on both sides of the wall
  that turns and sways, a neon in the window that goes with it, a line on the shop card. Saved, the same for everybody in co-op. The floor lamp by the door had to move.
* ✅ **Fish swim round things** (`FishMap`): every tank has a map of its free water, made from the real models. Before: up to half of the time inside something in a small full tank; now 0 % in all of them. A fish that gets a rock put on it comes out within a second.
  Four causes were left at the end: hollow castles counted as open water, two ways out that a fish kept switching between, an exit so close to the glass that a bigger fish isn't allowed there, and tails.
* ✅ **Floors** (`BedShape`): one closed body from the surface to the bottom pane, in every shape of tank, for all 24 floors.
* ✅ **Corners**: panes and silicone seams meet at every corner of every frame and shape (all looked at, clean and dirty).
* ✅ **Chests get to 100 %**: what only shows while the lid is open (or never) no longer counts as dirt, and the sponge's strokes on the lid reach the lid.
* ✅ **Snails**: grab one (hands, vac, net, or as a tiny diver) and rock the mouse: it stretches, stares at you, comes loose bit by bit and pops off. Let go too early and it sucks itself on again.
* ✅ **Siphon**: every squeeze presses the bulb, sends a slug of water up the hose, with gurgling and bubbles at the hook; after the third one it shoots through and runs. The hose fills up visibly. Friends see the same.
* Co-op version **TF-1.0.18**: every player needs the new build. Old saves load (their shop is open).
* Tests: new `swim` (also `-tf_what corners`, `-tf_only N` = the same tank six times), `sign`, `cars`. Checked again after it: saveload, care, caught, shop, cleanfeel, tanklife, shrink, ride, water, folk, workshop, town, look (123 lots, 0 doubtful), play, backs (floors, 400 tanks in sizes), shapes, pond, viv, terra, toollook (use, water), park, zoo, hud, ui, loadtime, print, zfight, talk (4K), lines, bugs2, fishlife, decorate, perf; two players: `lan.sh` and `TF_MODE=tool` (identical sums), `shrinklan.sh`.
* Measured after it: shop with eight tanks 148 fps, ring road with the new cars 160 fps (1080p, quality 2), a trip to a job freezes the picture for 0.1 to 0.8 s.

### Voices, words, tubes (owner playtest 2026-12-25: "the npc talk noise is too robotic and not like a good voice", "connect everything on tanks with sense, use tubes or whatever is normal", "the text from the NPCs is way too high, you often can't even see it")
* ✅ **Recorded voices:** the made-up language is spoken by a real speech model now, not by a synthesizer: 48 recordings, a voice of their own for everybody with a name, the passers-by share the rest. Six moods (calm, happy, angry, …), lips follow the
  sound, never the same sentence twice in a row. Made by `Tools/voice/people.py`; the game only has the finished sound files.
* ✅ **Words you can read:** they used to float far above the head. Now they stand right over it on the screen, never outside the picture; when a customer speaks behind you, they appear at the edge with the name. Several people at once don't cover each other.
* ✅ **Everything is connected** (`TankLines`): cables run over the rim to a power strip at the stand with a drip loop, and on to a socket in the nearest wall. Canister and turbo filters stand on the floor beside the tank with an intake pipe and a spray
  bar, air pumps have a line with a check valve down to the stone, protein skimmers their air hose, terrariums a misting line along the lid, vivariums a pipe from the pump to the waterfall, ponds a garden socket post on the lawn.
  2,900 to 7,100 triangles per tank, at most 5 ms, made only when something is installed or taken out.
* Co-op version **TF-1.0.17**: every player needs the new build (some gear changed its size). Old saves load.
* Tests: new `talk` and `lines` (also `-tf_what places`: every tank of the shop and the 16 places). all OK: talk, folk, shop, bench, setup, pond, terra (shop, mess), viv, selltank, move, saveload, voice, cleanfeel, tanklife, care, caught, backs (floors), shapes, shrink, play, town, heist, loadtime, lan (identical sums)
* 🟡 Judged by numbers and pictures only: whether the voices are pleasant needs the owner's ear.

### Treatment jobs and the vet's case (owner request 2026-12-25: "research the top 2 illnesses of terrarium, vivarium and aquarium animals and the remedy, model a doctor's case with all the remedies, add treatment jobs, but unlocked later in the game by level")
* ✅ **Research** with sources in [`docs/VET.md`](docs/VET.md): white spot and fin rot (fish), soft bones and stuck shed (reptiles), skin fungus and red leg (amphibians).
* ✅ **The vet's case**, modelled in Blender: a lid that swings up with a chart of six animals, and six remedies in their places (Blue Drops, Yellow Powder, Calcium + D3, Shedding Soak, Antifungal Mist, Red Gel). They come up a little when you look at them.
  Take one out, put it back, shut the case and carry it to the tank.
* ✅ **The job:** examine the patients ([Hold E] with empty hands), read the diagnosis, give the right remedy (fish: the whole tank; land animals one by one), and remove the cause: vacuum the gravel, change the water, a new UV light, humidity,
  droppings, the pool. The remedy alone brings them to 60 %.
* ✅ **You see it on the animal:** white grains, frayed fins, swellings, old skin, fuzz, red legs; they fade while it gets better.
* ✅ **Later in the game:** aquariums from level 8, terrariums from 9, vivariums from 10, each with a letter from Dr. Gill. Before that a grey card in the job list says when. New trophy "Bedside Manner".
* ✅ Found while testing: the pump cleared the germy water by itself, so nobody needed the water change; a leaf in front of the crosshair kept you from examining; patients at 97 % didn't count as cured when the van left.
* 🟡 Pay and healing time (about 30 s) are set by feel.

### Six more goofy animals (owner request 2026-12-25: "add 2 goofy animals per type")
* ✅ **Aquarium:** Snorkel Bass (mask, snorkel, rubber duck ring: it can't swim), Taxi Boxfish (four wheels, a lit roof sign). **Terrarium:** Caravan Tortoise (awning, satellite dish, fairy lights), Viking Dragon (horned helmet, braided beard, a shield on its back).
  **Vivarium:** Lifeguard Frog (sunglasses, whistle, lifebuoy), Handbag Caiman (sun hat, pearls, a handbag cut from a holiday shirt).
* ✅ Turned parts of nine animals were inside out (the taxi's wheels, the bass's goggles, the caiman's hat, the frog's whistle, the caravan's dish; the older Baguette Python, Business Gecko, Frog Prince, Loch Mess): `lathe` wound them inwards. Rebuilt; no shape changed. `check_out.py` now looks at the animals too (it used to skip every model with bones).
* ✅ All in FishMart under "Oddities" from the level of their rarity. Now and then one lives in a customer's terrarium, or is an extra guest in a vivarium if it gets along with everybody there.
* Co-op version **TF-1.0.15**: every player needs the new build. Old saves load.
* ✅ Found while merging: the five new items of the playtest (sip bowls, dustpan, Travel Tank) stood in the middle of `ItemDB`, so every aquascape and vivarium piece in an older save would have turned into a different one. They come after the
  vivariums now (`ItemDB.Playtest`).

### Real rooms in every house (owner, 2026-12-25: "check whether all houses have several rooms; if not, rework them so they feel real")
Eleven of the job places were one room with a tank in it. Now, each room with a door, light, furniture and its own joke on the wall:
* ✅ **Sushi Zen:** kitchen (range, a tuna on the block), WC, tatami room. **Dr. Kraken's lab:** specimens, operating theatre, control room with a bunk. **BigFin Farm:** hatchery, feed store with a garden door, office.
  **Oceanarium:** pump room, sick bay for fish, divers' room. **Lighthouse:** galley with a stove, the spiral stairs to the lamp, the keeper's cabin. **Splashtopia:** lockers, showers and toilets, snack kitchen, first aid.
* ✅ **The two garden houses** behind the ponds were closed boxes: now kitchen, living room (koi: a tea room), bedroom and bathroom, in through the terrace door.
* ✅ **Stores and zoo:** a staff room behind Reef & Ripple, a workshop in Sparky's, an animal kitchen and a nursery in the zoo's Rainforest House.
* 32 new pieces of furniture made in Blender (`Tools/blender/p_rooms.py`). Customers walk through the new rooms. Test: `houses` (all 13 job houses, nobody in the furniture, every room photographed from both ends).
* Left as they are: Scales & Tails and Glass Act's neighbours (no room on their lots behind the shop floor).

### Owner playtest (2026-12-25, 25 points)
1. ✅ **Grass everywhere**, high grass, flowers, ferns, new bushes (`Meadow.cs`, `TF_Grass.shader`): 8,000 to 21,000 plants round the player, none on asphalt or in houses; they bend away from whoever walks through.
2. ✅ **Unpacked items** land on the ground instead of floating. 3. ✅ **The pickaxe** winds up far too long, whirls, bounces off and makes the miner's eyes jump.
4. ✅ **Prompts** sit low, above the tool bar, no longer in the middle of the view. 5. ✅ **Everybody talks** in a made-up language, one voice per character.
6. ✅ **A net with fish in it** can't be swapped away: put them somewhere first. 7. ✅ **New items after a level-up** wear a NEW sign until you looked at them, then never again.
8. ✅ **The dentist's:** reception, waiting room with patients, treatment room with a screaming patient, X-ray, lab, WC. 9. ✅ **The critter carrier** is a closed box with a floor, air holes and a door.
10. ✅ **Terrariums by glove:** reach in, one animal at a time. 11. ✅ **Front doors** open and shut ([R]). 12. ✅ **Thrown into the van** = stowed.
13. ✅ **Nobody climbs through the lid** any more. 14. ✅ **The brush** leaves decor alone unless you are in the tank.
15. ✅ **Shrunk into a terrarium** you walk on the ground and pick up droppings; hungry animals hunt you. A bite throws you out, big again, one arm short for a while: bone, cartoon blood, a face that hurts.
16. ✅ **Thermostat** at the top left of a terrarium: turn it to the right spot. 17. ✅ **Water bowls** (three). 18. ✅ **Fewer snails and less lime** in the shop.
19. ✅ **Prices** ([P]): +5, +10, +15 %: half, a fifth, at most one in twenty customers still buys. 20. ✅ **The rubber duck** always floats; the net pushes it about.
21. ✅ **Fish swim** with a wave from the head to the tail instead of shaking. 22. ✅ **The sunken rowboat** isn't see-through any more.
23. ✅ **Travel Tank:** an upgrade of the bucket, a little tank to carry. 24. ✅ **Changing the floor** = sweeping it up with hand broom and dustpan, then into the trash can.
25. ✅ **Photo mode** ([K]): the world stands still, the camera flies; formats for shop pages and social media up to 4K, blur, filters, poses, faces.
* Co-op version **TF-1.0.14**: every player needs the new build. Old saves load.

### Performance after the 25 points (owner, 2026-12-25: "after all of it do performance checks and see if anything needs optimising")
Measured with `perf -tf_what places` (RX 6950 XT, High, 1080p), before → after the work below. The meadows themselves are cheap (0.1 to 0.4 ms); what cost was the thousands of new bushes, and a great many small things.

| View | ms per picture | triangles |
|---|---|---|
| hill meadow (the worst place) | 7.3 → 6.2 (163 fps) | 15.1 → 9.4 million |
| trail | 2.7 → 2.4 (413 fps) | 3.4 → 2.1 million |
| in front of the shop | 4.4 → 3.7 (269 fps) | 8.9 → 5.9 million |
| ring road | 5.5 → 4.7 (212 fps) | 10.9 → 8.4 million |
| harbour road | 5.7 → 5.1 (197 fps) | 12.2 → 9.3 million |

* ✅ **Bushes far away are simpler** (`Greens` in `Town.cs`, `NatureArt.Coarse`, `Detail` in `Sight.cs`): plants stand in cells of 32 m; from about 40 m on (depends on the quality level) a coarse copy is drawn, and knee-high plants not at all.
* ✅ **Small scenery is joined** (`Game/Places/Bundle.cs`): furniture, fences and garden plants of the houses you only see from outside become one mesh per room and material; 6,467 → 4,818 things to look after.
* ✅ None of it shows: `perf -tf_what sight`, 128 views, at most 0.27 % of the pixels differ.
* ✅ **Loading:** the town builds in 8.2 instead of 9.9 s (behind the title screen), starting a game takes 0.8 instead of 1.4 s, the first trip to a job freezes the picture for 0.4 to 0.55 instead of 1.2 s
  (dirt masks are worked out on all cores, fish are modelled behind the title screen), every later trip 0.12 to 0.3 s.
* ✅ The new rooms run at 200 to 430 fps. Nothing else needed work: the parts left over cost 0.1 to 0.5 ms each.

### Found while testing the 25 points (2026-12-25)
* ✅ **Cups, tins, bottles and tubs were inside out** (68 Blender models, some of them since the terrariums): the game draws only the front of a face, so you looked through the near wall at the far one; labels and hoops were
  missing and the bottoms flickered on their tables. `lathe` in `Tools/blender/tflib.py` now winds outwards whichever way the profile runs, the models are turned round, `python Tools/blender/check_out.py` checks all of them.
* ✅ **`-tf_test zfight` had checked the first job 16 times** (there is no way from one job straight to the next). It goes home in between, fails when it doesn't arrive, and measures how much of an overlap can be seen: the jobs'
  own rooms are clean, the town has about 60 small spots left (window boxes of far houses, door rails, two patches of road line of about 25 x 30 cm).
* ✅ Road lines no longer sink into the asphalt in bends on a slope (the asphalt is cut along them), stop and give-way lines at crossings follow the slope. Sponge, brush and gravel vac said "Blast" (the washer's prompt) instead of "Press it on and scrub".
* ✅ A tool that changed its look (a sponge getting dirty) could fill the whole screen for one picture.

### Droppings can be picked up (owner, 2026-12-25: "how do I get rid of the animals' droppings?")
* ✅ **You couldn't.** Empty hands stopped at the pane, and no spot in front of a tank lets you look over the rim down to the floor (0 of 9 spots, any height). The tests had never noticed: they took the droppings out by command. Now empty hands
  take droppings, shed skins and rubbish (old boots, cans, socks in aquariums) through the front: look at it, [E], then [E] at the trash can (`PlayerTools.JunkNear`; a near miss counts, decor in front doesn't matter). The lid swings up.
* ✅ **You can find them:** 2 cm of brown on a brown floor was as good as invisible. While you look at a terrarium with empty hands, a little green whiff rises from each (`Fx.Whiff`), and the hint says what to do.
* ✅ Test: `-tf_test terra -tf_what mess` (an aquarium, three heights of terrarium, a vivarium; aimed and pressed like a player). Saves and co-op version stay (TF-1.0.13).

### Dirt on leaves (found 2026-12-24 while testing the clean-up)
* ✅ **Twelve aquascape pieces could never be scrubbed clean** (the Jungle Root stayed two thirds dirty): tools go through leaves to the wood, but the leaves got dirty too, however far out they hang. Now they get dirty only as
  far as a brush on the wood reaches (`DirtSurface.LeafReach`), and dirt no tool gets to disappears from older saves when they load. Jobs were never affected: they only put dirt where it can be reached.
* ✅ Co-op version **TF-1.0.13**: every player needs the new build; saves go on as they are. Test: `-tf_test cleanfeel` → REACH OK for all 240 models.
* ✅ Two tests judged wrongly and are repaired: `terrain` looked for the land in the old place, `toollook -tf_what use` brushed a spot that was clean already.

### Code clean-up (owner, 2026-12-24: "rework the code, make everything clearer, remove what isn't needed, make it easy to read")
* ✅ **Gone:** about 40 methods, 65 fields, 70 local variables and 40 parameters nobody used, unused `using` lines, three command numbers without a command, Unity's sample scene, an empty folder.
* ✅ **One layout everywhere:** one statement per line, braces on their own line, at most 140 columns (`.editorconfig`). Before that, up to 300 columns and five statements in a line.
* ✅ **Big files split by subject and sorted into folders** (`Game/World`, `Game/Places`, `Gameplay/Tools`, `Art/Tanks`, `UI/Hud`, `Tests`, …; map in `CLAUDE.md`). The tests, once a file of 5600 lines, are sorted by subject.
* ✅ **Long methods taken apart:** a command, an event, a model, a tool, a wallpaper pattern, a pen of the zoo is its own method with a name; the big switches are tables of contents. `HandsUpdate` went from 495 lines to 60, `CleanUpdate` from 420 to 67.
* ✅ **Nothing changed in the game.** Checked three ways: every method compared with the old build (compiled code), a fingerprint of 1558 models, textures, icons and sounds and of 2556 parts of all places (`-tf_test print`, new), and the test runs.
  The fingerprint paid for itself at once: splitting the record sleeves had turned all ten blank. Saves and co-op version (**TF-1.0.12**) are unchanged.
* Left long on purpose: lists of data, code that paints one picture or builds one model from top to bottom (sections have headings), test scripts.

### A high five you can see (owner, 2026-12-24: "the high five interaction between 2 players isn't visible")
What was wrong, seen with two players: whoever pressed [H] second never raised a hand (up and down again in the same frame, so nobody saw it), two who pressed at the same moment got nothing at all, with a tool in the hand
your own hand was not shown, and nothing ever clapped: one arm pointed at the ceiling while stars came out between the two, behind the name label.
* ✅ **[H] puts your hand up** for five seconds with a little wave ([H] again = down). Everybody within 2.8 m reads "[H] High five NAME!", whatever they are looking at.
* ✅ **Two hands up = one clap**, no matter who was first or if both press at once. The two step together, look at each other, hop, swing, and the palms meet between them, on every screen: slap, stars, a jolt, two laughing faces.
* ✅ **Hands full? Then it's the left one:** tool, box, bucket or hose stay in the right hand. Checked with all twelve characters (the palms meet to the millimetre although their arms differ).
* ✅ Prompt and name tag make way while you clap. Co-op version **TF-1.0.12**: every player needs the new build; saves are unchanged.
* Test: `TF_MODE=five Tools/lan.sh` (eight cases: who's first, both at once, tools, 2.6 m apart, a box, too far away) and `TF_MODE=fivechars Tools/lan.sh`: FIVEHOST OK, FIVEJOIN OK. Checked again after it: `carry`, `ui` (trophies), `heroes`, `Tools/shrinklan.sh`
  (its test tripped over a customer in front of the tank: they wait outside now) and four players with `Tools/lan4.sh`.

### Performance, measured (owner, 2026-12-24: "find out how smoothly the game runs with several of the realistic tanks in one room, before more is added")
New test `perf` (no window): the world camera draws as fast as it can. All numbers 1080p, milliseconds per picture, a → b = before, then after.

| View | RX 6950 XT, High | tiny chip in the processor (2 units), High | the same, Low |
|---|---|---|---|
| shop, no tanks | 5.4 → 2.4 (411 fps) | 65 → 37 | 13.5 (74 fps) |
| shop, 8 finished scapes and vivariums | 8.9 → 5.6 (180 fps) | 91 → 61 | 74 → 26 (39 fps) |
| in front of the shop | 8.1 → 3.7 (272 fps) | 87 → 47 | 19 (53 fps) |
| Reef & Ripple | 8.2 → 4.8 (209 fps) | 88 → 57 | 24 (42 fps) |
| ring road | 9.3 → 4.6 (218 fps) | 99 → 48 | 23 (44 fps) |

* ✅ **What can't be seen isn't drawn** (`Core/Sight.cs`): from inside a room only what a door or window lets through, from outside nothing that stands behind a wall, and nothing that would be a few dots. Before, the whole
  town (4,260 objects) was drawn behind the shop's wallpaper, three times over. The test compares every view with and without: town, a full shop and all 16 job places, 488 views, no visible difference.
* ✅ **No shadows from where no sun gets in:** what stands in a tank or on a shelf that the sun can't reach isn't drawn into the shadow map.
* ✅ **The ink lines cost half** (`Art/Kit/Ink.cs`): same picture (0.02 % of the pixels differ), two small steps instead of 66 samples per pixel and a copy of the picture.
* ✅ **The quality levels mean something now:** Low draws the world at 80 % (the interface stays sharp), without corner shade and with one shadow step; Medium has the corner shade at half size. Before, Low saved only 19 %.
* The street and the pieces built round the town's middle were one mesh of 340 m each; they are cut into 48 m cells (`MB.Cells`).
* ✅ Checked again after it: `loadtime`, `play`, `tanklife`, `town`, `terra`, `saveload`, `park`, `night`, `shrink`, `decorate`, `outline` (0.31 % of the pixels flip), `move`, `heist`, `scape` (job), `viv` (shop), and two players with
  `TF_MODE=scape Tools/lan.sh`. `park` and `shrink` failed, with the build from before this work too: both tests measured wrongly (a share of a 400 m² pane; growths of one tank against those of all tanks) and are corrected.
* 🟡 Not measured: a weak graphics card of its own (only the tiny chip in the processor as the worst case), and frame rates while two or more play.
* ⬜ Could still be gained, if ever needed: simpler models of the natural pieces from 4 m away (they are most of the triangles in the stores), pieces that share one draw call (their dirt is set per object: 0.4 ms for 8 tanks).

### The van's lettering (owner, 2026-12-24: "rework the text on the car, it runs over everything")
* ✅ The shop's name stands in two lines with the slogan below it, as one block in a free field: on the sliding door on the right, between the badge and the front door on the left. No seam, handle or stripe runs through it (`Locations.VanFields`, `VanLettering`).
* ✅ The water trailer: FRESH and SALT lie round the barrels between the bands (`Locations.Wrap`) instead of sticking through them, the level window and the fish / star sit in the field below, the second "~ fresh water ~" is gone.
* ✅ Every sign board shrinks its text to its own width (`Locations.FitSign`): the shop's own sign ran over its edge too, and a long shop name fits now.
* ✅ World signs are one-sided: no mirrored words from behind. Test: `vansign` measures every line against its field and takes six pictures: VAN OK / FAIL.

### Aquascapes (owner request 2026-12-24: a mood board of real aquascapes and moss terrariums, "as realistic as possible in the tanks, split into single pieces that can be arranged into the full picture but also work alone, and use them as templates for finished tanks to be cleaned in some jobs")
Everything about it: [`docs/AQUASCAPES.md`](docs/AQUASCAPES.md).
* ✅ **75 pieces, modelled in Blender** (`Tools/blender/s_*.py`): 34 of stone, wood and moss for aquariums, 15 for terrariums, 26 plants and mosses (twelve kinds of moss). 5 new floors, 3 new backdrops
  (a light screen that goes on with the lamp, a teal film, a black film for terrariums).
* ✅ **A natural look of its own** (`TF_Natural`): real stone, bark and moss textures with relief, leaves that let light through and move in the water, no ink lines. Clean water and glass are clearer everywhere.
* ✅ **16 finished pictures** (`Game/Scapes.cs`), 11 aquariums and 5 terrariums: Zen Garden, Bonsai Arch, The Wave (mossy and bare), Weeping Cliffs, Nature Corner, Night Jungle, Sunroom, Red Root Cube, Root Hill,
  Floating Isles, Moss Canyon, Fallen Giant, Cork Ledges, Misty Corner, Mossy Riverbank.
* ✅ **Building them:** a piece held next to its neighbour snaps into its place, also when you aim at the neighbour itself; a complete picture gives +40 XP, a trophy and better offers. Leaves end at the glass.
* ✅ **Jobs:** about half of the cleaning jobs with a tank of the right size bring a finished scape, overgrown, with its own title and story and 20 % more pay.
* ✅ **Stores:** an AQUASCAPING shelf in Reef & Ripple, the terrarium pieces in Scales & Tails, five finished scapes on show.
* ✅ **Dirt only where a brush gets:** the pieces hide each other, so a third of the dirt could not be reached; now the game works out what a player in front of the tank can see. The test brush reaches all of it.
* ✅ Found on the way: the price cards of both backdrop galleries stood half behind the ledge.
* ✅ Two players see the same tank and the same dirt from the first second. Older saves load (format unchanged); co-op version **TF-1.0.10**: every player needs the new build.
* Tests: `scape` (pictures, fit, items, build, store, job) and with two players `TF_MODE=scape Tools/lan.sh`. Checked again after it: `play`, `setup`, `saveload`, `decorate`, `workshop`, `terra` (shop, job), `tanklife`, `loadtime`, `putup`, `zfight`, `shapes`, `decor`, `care`, `town`, `backs` (sizes).
* ✅ The frame rate with eight finished tanks in one room is measured: see "Performance, measured".

### Terrariums (owner request 2026-12-23: "a new mechanic: terrariums too, with the classic animals that belong in them, decor and everything we already have, adapted for terrariums; research which animals live in them, what makes them what they are, and which decor, walls, floors and plants they have" + "model everything yourself in Blender with the MCP")

Research, sources and design: [`docs/TERRARIUMS.md`](docs/TERRARIUMS.md). Models and how they are made: [`Tools/blender`](Tools/blender/README.md).

* ✅ **68 animals** in three climates (desert, woodland, rainforest): geckos, dragons, skink, iguana, chameleons, snakes, tortoises, frogs, salamanders, tarantulas, scorpions, mantises,
  snails, colour morphs of most of them, and a few that are in no book (Disco Chameleon, Baguette Python, Business Gecko, Tiny T. Rex). Rigged in Blender; they walk, climb walls,
  branches and panes, bask, hide, sleep, hunt, hop, coil up and look at you.
* ✅ **Everything around them**, modelled in Blender too: 15 plants, 21 decorations, 10 sculpted walls and 3 posters, 10 floors, 9 devices (heat lamps, UV bars, rain), doors, mesh lid, gauge,
  carrier, spray bottle, crickets and all the other food.
* ✅ **Climate instead of water:** a lamp warms, rain systems, the spray bottle (new tool), plants, a wet floor and a bowl keep it damp. The tank card shows what the animals want; wrong climate = they get poorly
  (never dead), pale and unsellable. **Food** by diet, **droppings and shed skins** every morning, a **carrier** instead of the bucket, runaways on the floor.
* ✅ **Shop:** four ready-made terrariums, made-to-measure ones at Glass Act (Kind: Terrarium), all goods in AquaMart (switch Aquarium / Terrarium), animals in FishMart, 68 more pages in the Fishdex (165 now), care trays for the shelves.
* ✅ **Scales & Tails**, a new store on the corner of the Mega Mart car park with seven living terrariums.
* ✅ **Jobs** from level 2 (Edna, dorm, dentist, Pembertons, villa, Dr. Kraken): cleaning and setting up terrariums; new task "Get the climate right".
* ✅ **Three trophies:** Cold-Blooded (terrarium jobs), Zookeeper (animals you know), Weather Maker (the spray bottle). Animals that can't climb start and stay on the ground, never on a branch.
* ✅ Save format 8 (older saves load: checked with copies of two real ones), co-op version **TF-1.0.9**: every player needs the new build.
* Tests: `terra` (shop, job, setup, store, animals, sets, items, sizes, old = an older save) and with two players `TF_MODE=terra Tools/lan.sh`.
* Checked again after it (one test at a time): `play`, `setup`, `saveload`, `progression`, `town`, `look` (123 lots, 0 doubtful), `tanklife`, `water`, `care`, `putup`, `shapes`, `perks`, `ui`, `hud`, `carry`, `bench`, `decorate`, `feedback`, `loadtime`, `title`.

### Owner playtest (2026-12-23, 9 points)
1. ✅ **The sponge cleans outside only.** Over the rim you could wipe the smudges off a pane's outside from within
   (`PlayerTools.FromInside`: which way the ray goes through the glass). The washer from inside only reaches the algae, and only in a drained tank.
2. ✅ **Figures as tall as their camera.** The camera is at 1.5 m (`NetPlayer.EyeH`, was 1.62), the chibi heroes are scaled up towards it
   (`CharRig.size / sizeK / Fit`); in a van seat, on a ride and in the menu's class photo they keep their old size.
3. ✅ **Loading.** Every trip built the whole town again (5.3 million vertices, 2.3 to 2.9 s of frozen picture) and nothing ever freed the
   old meshes (+200 MB a trip). Now the town is built once and kept (`Game/Places/TownKeep.cs`), the walkers too (`Folk`), old meshes are freed
   after each trip, and the phone's quick travel fades the screen first like driving does. Measured (`-tf_test loadtime`): a trip freezes
   the picture for about 0.1 s (up to 0.9 s the first time you see a big job), memory stays level. The title screen builds the town in
   small steps while you are in the menu, so starting a game takes 1 s instead of 6. Longest hitch in the menu meanwhile: 0.33 s.
4. ✅ **Lime crust in corners** grows on along the next pane instead of poking out of the tank (`GrowthView.FindSides / Wrap`).
5. ✅ **Light bars** end at the glass on every size and shape (`TankView.LightScale`).
6. ✅ **Revving:** gas and brake together ([W] + [Space] or [W] + [S]): the van squats, howls into the limiter, smokes, and shoots off when
   you let go of the brake; backfires when you let go of the gas. Everybody sees and hears it (flag bit 32 of the player state).
7. ✅ **Price cards:** one readable card for every shelf (`Gameplay/Views/PriceCard.cs`): own shelves, the sale shelf, the stores.
8. ✅ **The lake** is 132 × 92 m (was 60 × 40) with seven islands (they stop the boat and the searchlight: hide behind them), 16 bubbling spots,
   lily pads, reeds, four boats and a beacon at the dock. **Fishing** (`Gameplay/Player/Fishing.cs`): a rod in both hands, [Hold LMB] aims the cast,
   the float dips, nibbles, goes under, [LMB] strikes, then keep the tension in the green zone while the fish runs. Harder fighters are
   rarer fish; a clean fight can bring two. Too tight for too long snaps the line. Everyone sees rod, line, float and the fish leaping into the boat.
9. ✅ **Loot shelf:** at the heist a rack on the van's side holds six buckets ([E] at the van with a bucket in your hand, [E] on a bucket to take
   it down). Their fish come home with whoever stowed them.
* On the way: the moon is a moon again (at night the sky showed the sun's huge disc), night clouds are dark wisps, the loot counter counts the
  whole crew's fish (buckets and the van's shelf too), and the ranger warning says how far away the ranger is.
* Tests (new): `loadtime`, `feedback`, `angling`, `rack`, and with two players `TF_MODE=lake Tools/lan.sh`.

### Tank backdrops and floors (owner request 2026-12-23: "the backs of the tanks need more detail: research aquarium backgrounds and how zoos and Sea Lifes do it, change them, add alternatives in moss, grass, stone, plants, wood, branches, waterfalls and so on; the same for the floor")

Research, sources and recipes: [`docs/BACKDROPS.md`](docs/BACKDROPS.md).

* ✅ **24 backdrops** (4 painted posters, 20 sculpted walls) and bare glass; the waterfall and the sand falls really run, leaves, kelp and grass sway, lava glows.
* ✅ **24 floors**, stones, leaves, shells, coins and tiles as real geometry; carpets of moss, grass, clover and seagrass.
* ✅ **Buying and putting up:** AquaMart > Setup > Floors / Backdrops, a gallery wall and a floor shelf in the fish store, a row in the tank designer. [E] with the
  panel in your hands: it slides in with bubbles, decor and snails make room, the old one lands in your hands.
* ✅ **Cleaning:** a sculpted wall grows its own algae (surface 5 of a tank); brush, washer and tiny diver scrub it. It counts as "inside glass".
* ✅ **Everywhere:** all day jobs, the villa, the manor, the zoo's Rainforest House (a flooded forest on leaf litter), the ocean park (a reef behind the Big Blue, a
  wreck in the shark tunnel); homes have two or three looks and change now and then. Setup jobs bring a backdrop to put up.
* ✅ Save format 7 (older saves load), co-op version **TF-1.0.8**: every player needs the new build.
* Fixed on the way: the temple wall could hang the game in some tank sizes; the "Flooded Forest" and "Lake Malawi" signs in the zoo were half hidden.

### A prettier menu and HUD (owner request 2026-12-23: "make the menu and the HUD more visually pleasing")

* ✅ **One kit** (`UI/Kit/Skin.cs`, `Glyphs.cs`): dark tank glass, bars filled with moving water, windows that are little aquariums (hood, lamp, weeds,
  gravel), drawn icons, and every key in a text shown as a key cap (`KeyText`; pad buttons too).
* ✅ **HUD:** level badge, money pill, day / debt / phone chips; job panel with a water bubble per task; hotbar tray; tank card with an icon per
  value; a hold ring round the crosshair; messages with an icon each on the left, big ones for trophies and level-ups; a wave washes over the screen on a trip.
  The song that is on shows small at the bottom left (owner: "to declutter the HUD"), the chat stands on top of it. A finished job drops its stars in one by one.
* ✅ **Menus:** title behind a curtain of water; the main menu and the pause menu are plain words with one slab of colour that glides to
  the chosen entry (`UI/Menus/MenuList.cs`; arrow keys + Enter work too). Owner: no goldfish and no text line at the logo, no candy buttons ("childish"): **buttons are flat, one
  accent colour, words only**. Save slots, character select, options with tabs, water sliders and switches,
  controls page made of key caps, pause, error and connection screens.
* ✅ **Phone, radio card, night panel, tank designer** in the same look; AquaMart's eight sections are one row of icons.
* ✅ **Tests without a window** (`Core/Offscreen.cs`, `Tools/seq.sh`): silent, 30 fps, lowest priority, one after the other, each waits until the PC has room.
  New test `hud`; `hud`, `ui` and `play` also look for icons with nothing in them (ICONS OK). Looked at in 1080p, 1440p and 4K.
* Tests never write the player's settings any more (`Options.Save`), `-tf_ui 1.25` tries another UI scale, `title` and `ui` check that every menu entry can be hit (MENU OK).
  Co-op checked with two and four players (VAN SYNC, HOSTQUIT, SHRINKLAN, 3 x MATCH). ⬜ Not run with the new menus yet: the `pad` test (it needs a real window).
* Fixed on the way: the icon drawn last in a frame could come out empty (`Icons.Render` left its texture as the active target).

### Flipper FM: new music and a radio (owner request 2026-12-23: "make new music for the game with FL Studio, at least 5 new songs that rotate, or add a radio")

Both: ten songs that rotate, on a radio.

* ✅ **Ten songs, four jingles**, composed for the game and rendered by FL Studio: Scrub the Funk (title screen), Lazy Goldfish, Algae Bossa,
  Surf 'n' Scrub, Bubble Disco, Night Shift Shrimp, Captain Flipper's Polka, Moonjelly Waltz, Coral Skank, Pressure Washer. 23
  minutes in all, every one at −16 LUFS. The FL Studio projects (`Tools/music/projects`) and the scores are in the repo;
  `python Tools/music/make.py --edited <song>` puts a project changed by hand back into the game.
* ✅ **Rotation:** a shuffled bag, no song comes back before the others were on; a jingle with a line from DJ Clam after every other
  song. The song goes on when the crew drives to a job. Night jobs play sneaky songs, an alarm puts Surf 'n' Scrub on until it is over.
* ✅ **Four stations:** Flipper FM 98.7 (everything), Reef Grooves, Lagoon Lounge, and AquaCorp Hold, where the game's old loops
  found a job as hold music.
* ✅ **Controls:** [N] next song, [M] on / off, the Radio app (now playing, progress, stations, song list, volume), a widget on the phone's home
  screen, a boombox on the shop counter ([E]), a switch in the options. A card with the record sleeve names each new song.
* ✅ **Co-op:** the host's radio leads, everybody hears the same second of the same song (measured: 0.01 to 0.14 s apart, also when the guest's game hangs for 1.3 s in the middle of a song change); anybody may turn the
  knob; pause and volume are personal. Fixed on the way: guests used to hear the title music for the whole game.
* ✅ The boombox pumps and hops, notes float out of it; dancing players hop on the beat, all together.
* Checked with `Tools/radio.sh` (RADIO OK in all parts, RADIO SYNC OK), pictures at 1080p, 1440p and in a 3840 px wide window (the monitor is 1440p high: no real 2160p picture), plus `play`,
  `saveload`, `night`, `ui`, `pad`, `town`, `zfight`, `Tools/lan.sh`, `lan4.sh` and `hostquit.sh`. The songs were checked by measurement (loudness, tuning, tune against band), **not by ear**.

### Owner round 11 (2026-12-23, 12 points), part 3: the tools

All twelve points are done. Point 4, "polish the tools, add small fitting effects while using them":

* ✅ **All seven cleaning tools rebuilt** from one shared kit (`Art/Tools/ToolKit.cs`: soft lofted bodies, ribbed rubber handles, brass
  collars, see-through tubes, one accent colour per tier: orange, cyan, gold). First-person models, the tools on the glass, the
  other players' tools and the hotbar icons come from the same parts.
  * Sponge with a scrub pad, pores and a colour per tier (yellow, pink Mega Sponge, Magnet Sponge with a horseshoe magnet and the
    inner pad clipped on top). Gravel vac = a clear tube with real stones whirling inside, the grip slides out in deep tanks so your
    hand stays above the rim. Siphon = squeeze bulb and a hose that really runs from the rim into your hand, with bulges of water
    pumping through it. Pressure washer with a pressure gauge whose needle jumps when you fire, the MK2 with twin lances. Net with
    a clear mesh bag, brush like a giant toothbrush, a proper yarn mop.
* ✅ **Effects at work** (`Gameplay/Tools/ToolFx.cs`, the same calls for you and for everybody else's tool): soap suds that cling to the
  pane, slide down and pop, a collar of foam round the sponge, drops running down, a glint and a squeak where the glass is already
  clean, algae flakes drifting off the brush, dirt being drawn into the vac, rings on the water round the net pole and under
  the filling jet, a net that drips when you lift it out, dirty water running out when you wring the sponge.
  Washer and trailer hoses shoot a real jet (`Jet`); the hose arcs over the rim into the tank; long blasts paint a small rainbow.
* ✅ Tools come up with a little overshoot when you switch.
* ✅ New test `-tf_test toollook` (`-tf_what hand | use | water`): every tool in every tier in the hand and at work, checks that each
  one still cleans / drains / fills / mops: TOOLLOOK OK. `TF_MODE=tool Tools/lan.sh`: the host watches the client work with all
  eight tools: TOOLHOST OK, identical sums.
* ✅ Icons in phone and hotbar are drawn sharper at 1440p and 4K; the Eagle Eye perk text no longer runs over its rank line.

### Owner round 11 (2026-12-23, 12 points), part 2
* ✅ **The filled shelves are gone** from the shop floor. Instead the player buys flat-packed shelves (AquaMart > Setup): Small $45
  (6 spots), Tower $80 (8), Big Fish $130 (6, shaped like a fish). [LMB] puts one up where the ghost is green (not in the doorway,
  on the delivery pad, or against a tank), [Hold F] packs an empty one away again.
* ✅ **Fish care to sell** (AquaMart > Care): 15 articles in display trays of six (flakes, pellets, wafers, gummies, shrimp, bites,
  conditioner, bacteria, salt, tonic, vitamins, water test, plant food, air stones, filter sponges). [E] at a shelf sets the tray
  down, a half-empty tray of the same article is topped up. Price tags, shoppers who pick single pieces, sales overnight in the
  shop report. Every article also works on your own tanks ([E] at a tank: food, clearer water, healing, …).
  Great-Uncle Barnaby sends the first shelf and a tray of Sunny Flakes after the tutorial.
* ✅ **Wallpapers and floors** (AquaMart > Interior): 12 walls and 11 floors for the shop, 8 and 8 of their own for the back room /
  workshop, level-gated, $60 to $900. Bought once, swapped for free, saved with the shop, the same for everyone in co-op.
* Code: `Game/Shelves.cs` + `WorldShelves.cs` (server), `Gameplay/Views/ShelfView.cs` / `ToolsShelf.cs`, `Art/Props/ShelfArt.cs` / `CareArt.cs`;
  `Game/ShopLook.cs` (catalogue), `Art/Kit/LookTex.cs` (patterns). Version is now TF-1.0.7 (new items and commands).
* Tests (new): `care` (put up, stock, blocked spots, top up, customer, overnight, pack, save), `looks` (every wall and floor).

### Owner round 11 (2026-12-23, 12 points), part 1
* ✅ **Dirt glow is a perk:** Eagle Eye (level 2, two ranks). Without it nothing glows; rank 1 outlines the last 12 %, rank 2
  the last 40 %.
* ✅ **Sponge:** holds 0.12 / 0.27 / 0.5 m² of grime (tiers 1 to 3). A full sponge no longer cleans: it pushes the dirt about
  and leaves it on the glass, nothing gets lost (`DirtSurface` smear). [R] wrings it out.
* ✅ **Magnet Sponge** instead of the magnet scraper: tier-3 sponge upgrade ($560, level 5) whose second pad rides along
  inside, every stroke cleans both sides. The inside is otherwise the Algae Brush's job. Shops that owned the scraper get
  their money back (`Meta.Recall`).
* ✅ **NPCs** live on their own layer (`Layers.Npc`): they walk round players, step aside and say sorry; nobody gets pushed.
* ✅ **Bucket fish** swim head first. **Snails and lime** only sit on real surfaces: panes, decor, gravel (`WorldTiny`,
  `MeshRay`); old saves are reseated on load.
* ✅ **Feeding** ([E] at a tank): the arm shakes a food tin, flakes float, sink and get eaten by the school, a heart at the end
  (`Feeding`, `ToolsFeed`, `Op.Feed`).
* ✅ **Gravel** is made of real stones (`TankView`), dirt is sampled at each stone's centre, so nothing slides under the vac.
* ✅ **Flickering surfaces:** `-tf_test zfight` finds faces that share a plane; `MB.NoFights` lifts coplanar faces apart when a
  mesh is built, `Mats.Behind(m, rank)` settles which wall / floor / lawn loses. 420 overlapping pairs in shop and town are
  down to 66 tiny ones. The ink outline is smoothed over its neighbours, so lines no longer crawl or break into dashes.
* ✅ **Joining players** appear when their town is built (their body stood at the world's origin and sent positions from there).
* Tests (new): `tanklife` (growths, bucket fish, feeding, NPC manners), `zfight`.

### Owner round 8 (2026-12-21: "the world feels flat: heights, terrain, a forest", "progression from small tanks to sea life, zoos, mansions with massive tanks", "real gravel, and decorating with a zoom, fading glass, place and rotate on the gravel", "walls don't reach up and need a polished look", "the sponge must not slide off the front pane", "heists as a break-in: residents roam, break in or lure them out, a bucket", "houses with bedroom, living room, kitchen, bathroom; people stuck in objects", "icons that look like the tools"; cloud session; ran in Unity on 2026-12-22, see round 9)
All eight points are built and on `main` since 2026-12-22 (commits f6e4435 … f3d4a9f). 🟡 = still to be judged
by hand.
* 🟡 **Terrain** (`Game/Places/Terrain.cs`): the town sits in a valley. Foothills rise behind the forest belt into mountains with
  rock on steep faces, snow on the peaks and far forests that fade into a blue haze (camera far clip 1100 m). North of the
  town a **forest hill** is walkable up to the town limits (x −127…197, z ≤ 175): the **Wildwood Trail** starts at a fenced
  trailhead on the north avenue (signs, yellow markers) and climbs ~16 m through the wood (trees with trunks you bump into,
  boulders, logs, stumps, ferns, wildflowers) to the **Harbour View lookout** (deck, rail, benches, a coin binocular) with an
  open meadow below it, so the view over the town is clear. Slopes stay under ~30°. The van stays in the valley.
* 🟡 **Bigger jobs later** (`Game/Places/Venues.cs`): the level table runs to 13. **Castellane Manor** (loc 16, level 7): marble
  hall with a 6 m grand tank, a round column tank and a bow-front tank, a library gallery up a staircase, kitchen, bedroom
  and bathroom wing. **Wildwood Zoo** rainforest house (17, level 9): an 8 m flooded-forest tank, a Malawi wall tank, a hex
  pillar and an Amazon tank among jungle plants. **Sea Life Bay** (18, level 11): a 14 × 4.6 × 4 m ocean tank cleaned from
  the floor and from a steel catwalk round its top half, a jelly column, a touch pool and a whale under the roof. Visitors
  wander and point (no fines). The venues pay 1.5× and hold up to 42 fish; Sea Life's ocean tank is never drained
  (glass, gravel and decor only). Hoses and siphons scale with volume, the brush and vac reach deeper, the net works
  along long tanks, decor is capped at 24 per tank.
* 🟡 **Real gravel:** the bed is a mesh of low-poly pebbles in the substrate's colours, also pressed against the glass;
  gravel dirt and the vac still work on it, a substrate swap rebuilds it. **Decorate view:** holding decor or a plant at a
  tank zooms in a little, fades the panes and their dirt, and shows the piece on the gravel where it will stand; [Q] / [R]
  or [Scroll] turn it in 15° steps, [LMB] sets it down.
* 🟡 **Walls** run up into the ceiling and close their corners; skirting board with a cap, painted panelling under a chair
  rail in homely rooms, a stepped cornice; wallpapers at 256 px with anti-aliased patterns over a paper grain.
* 🟡 **Sponge:** a held stroke stays on the surface it started on (no hopping from the front pane to a side pane, the gravel
  or a rock).
* 🟡 **Houses:** Edna, the dorm, the Pembertons and the villa get a wing behind the living room with a fitted kitchen
  (garden door), a bathroom and a bedroom, each furnished, lit and windowed. Customers wander between spots all over the
  house and come back to watch; spawns and goals snap to free NavGrid cells and an NPC inside furniture walks out first.
  Only the manor has a second level (the gallery); ordinary houses are still one storey.
* 🟡 **Heists as break-ins:** Lady Goldfinch and Jenkins walk the lit villa and lock doors left open. [Hold E] picks a lock
  (4 s garden door, 8 s front deadbolt; residents next to it hear it), [Hold F] kicks a door in (everyone comes running and
  calls the police when they find it), [E] opens / shuts / unlocks from inside. The doorbell sends someone out to the front
  path and leaves the front door open until they lock it again; ringing four times calls the police. Being seen inside, or
  outside with their fish, calls the police. Every player starts with a full bucket.
* 🟡 **Icons:** the hotbar shows each tool's own model (handles and hoses cut short so the working end fills the picture),
  Hands is an open hand in the player's skin colour, drawn in a fixed studio light.
* Tests (new): `houses`, `heist`, `decorate`, `venues`, `terrain`. To run in Unity: those plus `night`, `tour`
  (`-tf_from 1 -tf_to 18`), `town`, `jobtown`, `windows`, `cleanfeel`, `play`, `shop`, `saveload`, `progression`, `lan.sh`.
* Needs a human at the controls: the hill walk and the view from the lookout, heist timing (pick times, how fast residents
  notice), the decorate zoom, how the pebbles look up close and at 4K.

### Owner playtest round 7 (2026-12-21, 29 points; cloud session; ran in Unity on 2026-12-22, see round 9)
All 29 points are built and on `main` since 2026-12-22. 🟡 = still to be judged by hand.
* 🟡 **Van:** a passenger no longer clips through the driver: remote players sit on their seat of the local van (no
  lag), with driver and passenger poses and no tool in hand. Driving into a job's or the shop's driveway fades to
  "Driving to …" and keeps the crew in their seats (it froze and threw you out of the van).
* 🟡 **Loading zone:** jobs 1–13 get a painted LOADING ZONE in front of the house. Setup deliveries, parts, gravel and
  decor packages land there. Van cargo (the Pro Cleaning Table case) rides to the job, is unloaded into the zone and
  rides home again (it used to land back in the shop's delivery area).
* 🟡 **Shop:** shoppers browse from the front of the display tanks (they stood in the back room). Both starter tanks
  have a filter, heater, light and air pump (old saves get the missing pump, shop format v6).
* 🟡 **Grid and moving:** [Hold F] on a display tank lifts a green / red ghost of its footprint that snaps to a 25 cm
  grid; [Q] / [R] turns it, [LMB] sets it down with water, fish, decor and gear inside. The server checks the spot.
  Things put down on the shop floor snap to the grid ([V] toggles). Stations (bench, PC, table) stay where they are.
* 🟡 **Balance:** tier-1 tools clean at 60% (tier 2 1.3×, tier 3 2.3×), the level curve is ~1.6× longer, day jobs
  pay ~15% less; old saves keep their level. Cleaning tasks count as done at 80%; polishing all of them to 97% pays a
  spotless bonus (+25% pay, +35% XP) and the fifth star.
* 🟡 **Tools:** the gravel vac no longer drags you sideways at the edges; the net hoop is smaller and reaches the
  gravel; the Pro Net holds the 6 fish it promises; no grime flash on the bench after a repair, and the repaired
  device can be picked up; scrub sounds at the cleaning table and bench; smoother in-hand scrub poses.
* 🟡 **Magnet Sponge** (tier-3 sponge, now $560, level 5): every stroke cleans the outside and the inside of the glass.
  The **pressure washer** aimed into a tank slowly tops it up with fresh tap water.
* 🟡 **Water:** buckets start empty ([E] at a tank scoops, the hose fills, [F] pours); a thrown bucket spills a puddle
  and its fish flop; a thrown fish bag bursts. Fish bags are see-through with sloshing water and the fish inside.
  Overfilling a tank spills onto the floor; puddles dry slowly, make runners slip and cost money if left at a client's.
  The mop appears while there is water on the floor.
* 🟡 **Shrink:** shrunk on top of a tank you fall in and swim (you walked on the bottom); [RMB] throws a carried tiny friend.
* 🟡 **Ponds:** a rounded flagstone rim with overhanging stones, grass tufts and rock steps; no dirt behind the steps
  or under the rim (masked out). Outdoor pond gear: Pond Box Filter, UV Pond Filter, Pond Aerator, Koi Air Station
  (ponds only; aquarium gear is refused on ponds).
* 🟡 **Heists:** a full bucket waits by the van; fish dropped in count as loot and ride home on a clean getaway.
* 🟡 **Drivable decor:** a tiny diver swims up to decor of the right size and gets in with [E]: the Sunken Car drives over
  the gravel, the Submarine and the UFO fly ([Space] / [Ctrl]), the Rowboat, Pirate Ship, Rubber Duck and Bathtub rise
  to the surface and float. Chase camera, motor or paddle sounds, bumps into other decor, fish scatter, [LMB] honks
  (squeak, sonar ping, cannon, beam …), [E] gets out. A boat parked on the surface stays afloat and follows the water
  level. Other players see the rider sitting in it.
* 🟡 **Chests:** the treasure chests have a real hinged lid: [F] opens / shuts it (a tiny diver uses [E]); the Bubbling
  Treasure Chest burps bubbles under water now and then.
* Tests (new or extended): `move`, `water`, `ride`, `shrink` (sh09), `shrinklan` (throw), `pond` (POND GEAR, POND STEPS
  CLEAN), `night` (LOOT BUCKET, LOOT HOME). To run in Unity: those plus `play`, `shop`, `saveload`, `progression`,
  `bench`, `workshop`, `cleanfeel`, `fishlife`, `perks`, `lan.sh`, `lan4.sh`.
* Needs a human at the controls: driving feel (speeds, chase cam), the hand-scrub poses, pond looks.

### Cloud session 2026-12-17: verified locally in Unity on 2026-12-17

The cloud work was built and run on a second Windows PC (Unity 6000.7.0f1 from the Hub): **0 compile errors** (the
code had only been checked against API stubs), and every test below passes. Results of that run:
`ui` (TROPHIES OK, 1080p and 1440p identical), `tools`, `selltank`, `caught`, `Tools/hostquit.sh` (HOSTQUIT OK, the
client lands on "The host ended the session." in about 6 s), new `pad`, then `play`, `shop`, `saveload` (now also
compares the career counters and trophy count), `progression`, `cleanfeel`, `fishlife`, `perks`, `workshop`, `night`,
`Tools/lan.sh` (sums identical) and `Tools/lan4.sh` (a, b, c MATCH).

* ✅ Tool hint (2026-12-17): small line above the hotbar, fades after 6 s (faster while the tool is in use); keys are now
  written in brackets so they turn into pad buttons, a no-break space keeps "[F] pocket" together, and the box is wider
  so the net hint fits on one line at 1080p.
* ✅ Name tags (2026-12-17): overlapping remote tags stack (checked in `lan4.sh`: Lateo's tag sits above Cleo's). Fixed:
  the tag of the player or NPC under your crosshair is hidden, because the crosshair label already names them (the
  name used to show twice, offset).
* ✅ Host quitting (2026-12-17): clients land on the error screen with the reason (`hostquit.sh`).
* ✅ New tests (2026-12-17): `tools`, `selltank`, `caught`, `hostquit` / `joinquit` all pass.
* ✅ Trophies and career stats (2026-12-17): page, stats tab, unlock toast during play (also seen in `play`: "Busy Bee
  BRONZE" at the payout). The medal dots under each icon are now drawn circles (the text dots were tiny and silver looked
  like "not earned").
* ✅ Controller (2026-12-17), automated: new `-tf_test pad` adds a virtual gamepad and checks the left stick walks, the
  right stick looks, RB switches tools, the hint names pad buttons, View opens the phone, the left stick steers the cursor
  onto an app (the pad stays the active device while the cursor is warped), A opens it, the right stick scrolls the list,
  B goes back and closes, Menu pauses and B resumes, a key press hands the prompts back to the keyboard. Toasts and the
  "[TAB] Phone" / "press [E]" hints now name pad buttons too. Still needs a real pad in human hands: rumble strength,
  stick speed, the sprint latch.
* ✅ Fixed (2026-12-17): numbers used the Windows region (a German PC showed "$4.321" and "1,5"); the game now always uses
  English formatting. Saves and options are binary, so nothing stored changes.
* ✅ Fixed (2026-12-17): a watching customer's eye icon covered their "HEY! THIEF!" shout; the speech bubble now grows
  upwards from above the eye.
* ✅ Fixed (2026-12-17): the "Net is full!" toast wrote keys as "E:" / "F:".

### Before that

The hands-on tools, water trailer and new heads/hands (cloud session, 2026-12-16) were built and tested in Unity
on 2026-12-16: 0 compile errors; `play`, `shop` (fills from the trailer hose), `saveload`, `progression`,
`lan.sh` and `lan4.sh` all pass. Added a camera lean-in so the reaching arm isn't a 1 m pole.

Still open from that work (feel tuning needs a human at the controls):
* Rub speed, magnet slip speed, vac clog rate, sponge grime rate, net catch radius / hoop speed, hose length.
* ~~The sleeve is a plain toon cylinder~~ → replaced by `ArmRig` (2026-12-16).
* Check the hose path around doors at every location (`-tf_test tour`).

After that, pick from section 6 (known issues) and section 5 (backlog).

## 4. Next up (ordered)

1. ✅ Shop-systems verification (repair, buying, tank boxes, feed, sleep, overnight sales, stealing, save/load).
   Still untested: `Cmd.SellTank`, getting caught stealing (customer watching), live NPC shoppers while you're in the shop.
2. ✅ Phone / jobs / story / progression pass: `tour` visits all 11 job locations (crew now arrives facing
   the front door), `ui` screenshots every menu and phone app (identical layout at 1080p and 1440p),
   `progression` covers debt payment → finale job (level 9) → a half-done finale is refused → ending.
   Still to do: tool-unlock purchases (AquaMart, level-gated) aren't covered by a test yet.
3. ✅ Multiplayer pass: `Tools/lan4.sh` runs host + 3 clients on one PC: shove / hose / high-five in the shop,
   job travel, client B leaves and rejoins at the job, client C joins late mid-job. All four end with
   identical dirt checksums (prints MATCH per client). Not covered yet: the host quitting mid-job
   (clients should return to the title with a message) and two PCs on a real network.
4. ✅ Polish: UI checked at 1080p, 1440p and 3840×1440 ultrawide (canvas scaler now uses Expand, so the
   1920×1080 layout always fits; 4K 16:9 scales identically to 1080p). 1080p is the first-start default.
   Credits screen (title, bottom right). Options save on Done / Esc. Title logo gradient fixed.
   Not done: a sound-mix pass by ear; a real 3840×2160 screenshot (the dev monitor is 1440p).
5. ✅ Final regression on 2026-12-16: `play`, `shop`, `saveload`, `progression`, `lan.sh`, `lan4.sh` all pass.
   The public GitHub repo exists (`Teacan/TankFlippers`); every big step is pushed to `origin main`.

## 5. Planned / ideas backlog
* ✅ Rearrange jobs with a "client wish" (target layout/theme) and a style score (2026-12-30).
* ✅ More job modifiers: time pressure, VIP fish, escaped fish on the floor, a dirty-water flood (2026-12-30).
* ✅ Shop customisation: wallpaper and floor, the shop's name, decoration (2026-12-25). ⬜ Wall tanks. Custom sizes and 8 shapes: ✅ Glass Act (2026-12-17).
* ✅ Drive the van to jobs (2026-12-18, Harbour Heights). ✅ Weather, day and night (2026-12-30). ✅ Car wash, zebra crossings, traffic that
  reacts to the van at lights (2026-12-30).
* ✅ Fish breeding / rare variants in the shop; Fishdex completion rewards (2026-12-30).
* ✅ Achievements (crew trophies, saved with the game) and a statistics page: verified 2026-12-17, see section 3.
* ✅ Controller support: verified with a virtual pad 2026-12-17 (`-tf_test pad`), see section 3. Not yet: chat and emotes (Z / X) on the pad.
* 🟡 Blender-made assets: the terrarium animals, plants and decor (2026-12-23), the aquascapes and the vivariums (2026-12-24). The pipeline in `Tools/blender` works for anything else too.
* ✅ Terrariums: breeding (eggs, an incubator), animals to handle for shy customers (2026-12-30). ✅ Half water: the vivariums (2026-12-24).

## 6. Known issues
* 🟡 New tool mechanics need tuning by feel (see section 3); automated tests pass.
* 🟡 Hand mode re-centres only past 40% of the reach now (2026-12-17); tune `dz` in `FilterLook` by feel.
* 🟡 Each peer traces the hose path itself from the holder's (20 Hz) position, so a hose can bend around a
  corner slightly differently on different screens (cosmetic; the length limit is enforced by the holder).
* Fixed and verified 2026-12-17: overlapping name tags, the mid-screen tool hint, missing tests for tool unlocks /
  `Cmd.SellTank` / getting caught stealing / the host quitting, doubled name labels, "$4.321" on German PCs.
* 🟡 Not covered by a test yet: two PCs on a real network, a physical gamepad (rumble, stick feel).
* Fixed: hard light pools on floors, job spawns facing a wall, chunky sponge sleeve.
* The tutorial board shows one job only. This is by design.

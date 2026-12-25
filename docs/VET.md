# Sick animals and the vet's case

The two most common illnesses of aquarium, terrarium and vivarium animals, what helps, and what the game made of it (2026-12-25).
Code: `Data/Ailments.cs` (the list), `Game/JobsVet.cs` (offers, letters, unlocking), `Game/World/WorldVet.cs` (patients, case, cure), `Gameplay/Tools/ToolsVet.cs` (examine, take, give),
`Art/Animals/SymptomArt.cs` (what you see on the animal), `Gameplay/Views/VetCaseView.cs` (lid and bottles). Models: [`Tools/blender/p_vet.py`](../Tools/blender/p_vet.py), `vet.blend`.

This page is about a game. It is not advice for a real animal: a sick pet belongs to a vet.

## What the research found

| Home | Illness | How you see it | Why | What helps |
|---|---|---|---|---|
| Aquarium | **White spot (ich)** | white grains like salt on skin and fins, rubbing on objects, clamped fins, fast breathing ([MSD][msdfish], [Buce Plant][buce]) | a parasite whose cysts sit in the gravel, where no medicine reaches them | medicine in the water (formalin, copper, products with malachite green), repeated for days; vacuum the gravel |
| Aquarium | **Fin rot** | ragged, discoloured fin edges, no appetite ([Buce Plant][buce]) | bacteria, in poor water and under stress | clean water first, then a medicine against bacteria |
| Terrarium | **Metabolic bone disease** | soft or swollen bones, weakness, trembling ([Merck][merckrep], [University of Illinois][ill]) | too little calcium and vitamin D3, no UVB light | calcium and D3, a working UVB lamp, better food |
| Terrarium | **Stuck shed (dysecdysis)** | old skin stays on in patches ([Merck][merckrep]) | mostly air that is too dry | a lukewarm soak, never pull; more humidity |
| Vivarium | **Chytrid, a skin fungus** | discoloured skin, heavy shedding, clumsy movements ([MSD][msdamph]) | a fungus that lives in water and on damp ground | baths in an antifungal; take out shed skin, droppings and leftovers |
| Vivarium | **Red leg** | red belly and legs, tiny bleedings, tired ([MSD][msdamph], [Caudata][caudata]) | bacteria, mostly in dirty water and crowded tanks | an antibiotic chosen by a vet; test and clean the water |

No page gives an exact top two for terrariums and vivariums. These are the ones the sources call "common", "frequently seen" or name first; mites are the runner-up for reptiles
([Merck][merckpar]; a study of 529 bearded dragons: [AGRIS][agris]).

## What the game made of it

![The vet's case, open: six remedies and a chart in the lid](img/vet_case.jpg)

* **Dr. Gill's treatment jobs** come with the levels: **aquariums at 8, terrariums at 9, vivariums at 10** (`VetJobs.Levels`). Before that, the job list shows a grey card with the three levels. Each new kind arrives with
  a letter and a first job on the same day; afterwards three days in four have one. They are marked "✚ TREATMENT" and pay about like a 4-star job.
* **The case** stands in the loading zone. [F] opens and shuts it, [E] picks it up when it is shut, so you can carry it to the tank. Inside: six remedies. The chart in the lid shows which animal each is for. [E] takes one out, [E] puts it back;
  the bin refuses all of it, and a remedy that got lost turns up in its place again.
* **Examine first:** empty hands, [Hold E] at the tank. The diagnosis says what it is, which remedy it needs and what made them ill.
* **Give it:** [E] with the remedy in your hand. Fish get it through the water, the whole tank (or bucket) at once; land animals one by one. The wrong one does nothing and costs $20 at the end.
* **Remove the cause.** The remedy alone brings them to 60 %. The rest comes when the tank is put right:

| Illness | Remedy | And then |
|---|---|---|
| White spot | Blue Drops | vacuum the gravel |
| Fin rot | Yellow Powder | change water until it is clear (no filter does it for you) |
| Soft bones | Calcium + D3 | replace the dead UV light |
| Stuck shed | Shedding Soak | get the humidity right |
| Skin fungus | Antifungal Mist | pick up the droppings |
| Red leg | Red Gel | change the pool's water until it is clear |

* **You can watch it:** spots, frayed fins, swellings, old skin, fuzz and red legs are patches on the animal itself and fade as it gets better. Sick fish swim slowly and rub themselves; sick reptiles tremble. Cured patients
  count for the trophy "Bedside Manner".

## How it is built
* One illness per job (`JobOffer.Ill`, `Task.Treat`, `Task.WaterChange`). `FishRt.ill / examined / dosed / cure` are server state: `Op.Vet` 53 sends one animal, `Cmd.Vet` 77 asks (0 examine, 1 take, 2 put back, 3 give, 4 lid).
* The case's `count`: bit 0 = open, bit n = the remedy for illness n is out.
* `SymptomView` sews small patches onto the animal's own mesh, with its bones, so they move with it. It reads the skin's shape once per species.
* **A new illness:** a row at the END of `Ailments.All` and of the enum, a remedy model in `p_vet.py` + `PM` + `ItemDB.Vet`, a `case` in `World.CauseGone` and in `SymptomArt`, lines in `VetJobs`. The case has six places: a seventh needs a new tray.

## Checking it
`-tf_test vet` (`-tf_from -tf_to` 1..6 = which illness): a whole job each, from the offer to the pay, with the wrong bottle first; with 1 also the level gate and 600 random offers (`vt*`): VET OK / FAIL.
`TF_MODE=vet Tools/lan.sh` = two players at one patient: VETHOST OK, VETJOIN OK, identical "sums".

[msdfish]: https://www.msdvetmanual.com/en-gb/exotic-and-laboratory-animals/aquarium-fishes/parasitic-diseases-of-fish
[buce]: https://buceplant.com/blogs/aquascaping-guides-and-tips/common-fish-diseases-and-how-to-treat-them
[merckrep]: https://merckvetmanual.com/all-other-pets/reptiles/disorders-and-diseases-of-reptiles
[ill]: https://vetmed.illinois.edu/pet-health-columns/pet-reptile-environment-diet/
[merckpar]: https://www.merckvetmanual.com/exotic-and-laboratory-animals/reptiles/parasitic-diseases-of-reptiles
[msdamph]: https://www.msdvetmanual.com/en-au/exotic-and-laboratory-animals/amphibians/infectious-diseases-of-amphibians
[caudata]: https://caudata.org/cc/articles/illness.shtml
[agris]: https://agris.fao.org/search/en/records/65decfc40f3e94b9e5d1a650

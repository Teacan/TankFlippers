using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public static class Jobs
    {
        /// <summary>Cleaning tasks: done at <see cref="CleanDone"/> (nobody wants you chasing the last speck), and a job
        /// whose cleaning all reaches <see cref="Spotless"/> pays the spotless bonus.</summary>
        public static bool IsCleaning(Task t) => t == Task.GlassIn || t == Task.GlassOut || t == Task.Gravel || t == Task.Decor;
        public const float CleanDone = 0.8f, Spotless = 0.97f;
        /// <summary>Progress at which a task counts as done.</summary>
        public static float DoneAt(Task t) => IsCleaning(t) ? CleanDone : 0.95f;
        public static bool Done(Task t, float p) => p >= DoneAt(t);

        public static readonly string[] TaskNames =
        {
            "Catch all fish (net > bucket)", "Drain the water (trailer hose)", "Brush algae inside glass", "Wipe smudges outside glass",
            "Vacuum the gravel", "Scrub decor & plants", "Replace broken equipment", "Refill with the right water",
            "Put the fish back", "Remove junk from the tank", "Add the new decorations", "Swap the gravel (scoop out, pour new)",
            "Pour in the gravel", "Install the new equipment", "Add the client's fish",
            "Poach fish from the lake", "Steal the prize fish", "Get back to the van and drive off", "Get the climate right",
            "Examine and treat the patients", "Change water until it is clear"
        };
        public static readonly string[] TaskShort = { "Catch fish", "Drain", "Glass inside", "Glass outside", "Gravel", "Decor",
            "Equipment", "Refill", "Return fish", "Junk", "Decorate", "New gravel", "Pour gravel", "Install gear", "Add fish", "Poach",
            "Heist", "Getaway", "Climate", "Treatment", "Fresh water" };

        /// <summary>Short task label for job cards (ponds have walls and a bottom, not glass and gravel).</summary>
        public static string TaskShortName(int t, int loc, Water w = Water.Fresh)
        {
            if (w == Water.Land && TerraJobs.Short((Task)t) is string s) return s;
            if (Locations.IsPond(loc) && t == (int)Task.GlassIn) return "Pond walls";
            if (Locations.IsPond(loc) && t == (int)Task.Gravel) return "Pond bottom";
            return TaskShort[t];
        }

        static readonly int[] SetupOrder = { (int)Task.Pour, (int)Task.Rearrange, (int)Task.Install, (int)Task.Refill, (int)Task.Climate,
            (int)Task.Stock, (int)Task.GlassOut };

        /// <summary>The job's tasks in the order they are best done (setup jobs: gravel before water before fish).</summary>
        public static List<int> Order(JobOffer j)
        {
            var l = new List<int>();
            if (j.Ill != Ailment.None) l.Add((int)Task.Treat);
            if (j.Setup) foreach (int t in SetupOrder)
                if (j.Has((Task)t)) l.Add(t);
            for (int t = 0; t < (int)Task.Count; t++) if (j.Has((Task)t) && !l.Contains(t)) l.Add(t);
            return l;
        }

        /// <summary>Task label for this job (setup jobs fill a new tank, ponds have walls, not glass).</summary>
        public static string TaskName(int t, JobOffer j)
        {
            if (j != null && j.water == Water.Land) return TerraJobs.Name((Task)t, j) ?? TaskNames[t];
            if (j != null && j.Setup)
            {
                if (t == (int)Task.Refill) return "Fill it with " + (j.water == Water.Salt ? "saltwater" : "freshwater");
                if (t == (int)Task.Rearrange) return "Decorate (" + j.decorWanted + " pieces)";
                if (t == (int)Task.GlassOut) return "Wipe off the fingerprints";
                if (t == (int)Task.Install) return "Put up the backdrop, install the gear";
                if (t == (int)Task.Pour) return "Pour in the new floor";
            }
            return TaskName(t, j != null ? j.loc : 0);
        }

        /// <summary>Task label for a location (ponds have walls, not glass).</summary>
        public static string TaskName(int t, int loc)
        {
            if (Locations.IsPond(loc))
            {
                if (t == (int)Task.GlassIn) return "Scrub algae off the pond walls";
                if (t == (int)Task.Gravel) return "Vacuum the pond bottom";
                if (t == (int)Task.Decor) return "Scrub the pond stones & plants";
            }
            return TaskNames[t];
        }

        static readonly string[][] Titles =
        {
            new[] { "" },
            new[] { "Grandma's Goldfish Spa", "Biscuit Crumb Emergency", "The 30-Year-Old Goldfish" },
            new[] { "Nano Tank Rescue", "Sock Retrieval Operation", "Exam Week Neglect" },
            new[] { "Waiting Room Refresh", "Drill & Fill (the tank)", "Floss the Gravel" },
            new[] { "Family Tank Overhaul", "Who Fed The Fish Cereal?", "Double Trouble Tanks" },
            new[] { "Omakase Clean-Up", "The Nervous Reef", "Not On The Menu" },
            new[] { "Golden Tank Polishing", "Rich People Algae", "Lady Goldfinch's Darlings" },
            new[] { "Specimen Containment", "It's Alive (and dirty)", "Glowing Gunk Removal" },
            new[] { "Industrial Muck Shift", "Breeding Tank Turnaround", "BigFin Deep Clean" },
            new[] { "Public Reef Display", "Showtime Clean", "The Crowd Is Watching" },
            new[] { "Ghost Tank Exorcism", "Midnight at the Lighthouse", "The Keeper's Last Request" },
            new[] { "THE LEVIATHAN TANK" },
            new[] { "Pond Life Rescue", "The Gnomes Are Watching", "Barbecue Season Prep", "Leaf Soup Emergency" },
            new[] { "Koi Garden Harmony", "The Ancient Koi", "Zen and the Art of Pond Cleaning" },
            new[] { "Moonlit Poaching" },
            new[] { "The Goldfinch Job" },
            new[] { "The Baroness Entertains", "A Tank the Length of a Bus", "Marble, Gold and Algae" },
            new[] { "Flooded Forest Spring Clean", "School Trip Season", "The Keeper's Big Day" },
            new[] { "The Big Blue" }, // (named after the day's tanks: ParkTitle)
        };

        /// <summary>Rough tank area by location (sets fish count and pay). 16-18 are the big venues.</summary>
        static readonly float[] AreaBy = { 0, 0.9f, 0.6f, 1.6f, 1.9f, 2.0f, 3.2f, 2.6f, 6.6f, 6.4f, 1.4f, 9f, 1.5f, 2.6f, 0, 0, 12f, 16f,
            38f };

        public static float Area(int loc) => AreaBy[Mathf.Clamp(loc, 0, AreaBy.Length - 1)];

        // ------------------------------------------------------------------ Sea Life Bay: today's tanks
        /// <summary>The tanks in the rock in slot order (SeaCave.Slots): 0-4 the giants, then the small ones.</summary>
        public static readonly string[] ParkTanks = { "The Big Blue", "Ray Lagoon", "Coral Wall", "Turtle Reef", "Kelp Cathedral",
            "Clownfish Corner", "Seahorse Garden", "Neon Nook", "Moray Holes" };
        static readonly string[][] ParkTitles =
        {
            new[] { "5 Million Litres of Trouble", "Dive into the Big Blue", "The Window Cleaner of the Seas" },
            new[] { "Rays of Sunshine", "Flat Out at the Ray Lagoon" },
            new[] { "Off the Wall", "Writing on the Coral Wall" },
            new[] { "Slow and Steady Cleans the Glass", "Turtles All the Way Down" },
            new[] { "Twelve Metres of Kelp", "The Kelp Cathedral" },
        };

        /// <summary>Which of the park's tanks a job is about: always one giant, more often than not a small one too.</summary>
        public static void ParkToday(int seed, out int main, out int extra)
        {
            var r = new System.Random(seed * 7 + 18);
            main = r.Next(5);
            extra = r.NextDouble() < 0.65 ? 5 + r.Next(4) : -1;
        }

        static void ParkText(JobOffer j)
        {
            ParkToday(j.seed, out int a, out int b);
            var tt = ParkTitles[a];
            j.title = tt[(j.seed / 7) % tt.Length];
            j.blurb = "Today's tank: " + ParkTanks[a] + (b >= 0 ? ", plus the " + ParkTanks[b] : "")
                + ". Pole tools reach the outside from the floor; for the inside, dive in by the keepers' door beside the window. " + j.blurb;
        }

        public static JobOffer Make(int loc, System.Random rng, int level, bool tutorial = false)
        {
            var def = Locations.Def(loc);
            var j = new JobOffer { loc = loc, seed = rng.Next(1, 1000000), client = def.client, water = def.water };
            var titles = Titles[Mathf.Clamp(loc, 0, Titles.Length - 1)];
            j.title = titles[rng.Next(titles.Length)];
            int t = 0;
            void Add(Task x) { t |= 1 << (int)x; }
            Add(Task.GlassIn);
            if (!Locations.IsPond(loc)) Add(Task.GlassOut);
            j.dirt = Mathf.Clamp(110 + def.level * 12 + rng.Next(-20, 40), 60, 240);
            if (tutorial)
            {
                Add(Task.Catch);
                Add(Task.Drain);
                Add(Task.Refill);
                Add(Task.Return);
                Add(Task.Gravel);
                j.fish = 4;
                j.dirt = 150;
                j.pay = 140;
                j.stars = 1;
                j.title = "Grandma's Goldfish Spa";
                j.blurb = "Grandma Edna's tank hasn't been cleaned since the moon landing. Catch the fish, drain it, scrub it, refill it and put the fish back. Easy!";
                j.tasks = t;
                return j;
            }
            bool massive = Locations.Massive(loc); // a tank the size of a house is never drained for a cleaning
            bool deep = loc == 11 || !massive && rng.NextDouble() < 0.6;
            if (deep)
            {
                Add(Task.Catch);
                Add(Task.Drain);
                Add(Task.Refill);
                Add(Task.Return);
            }
            if (j.dirt > 100 || rng.NextDouble() < 0.5) Add(Task.Gravel);
            if (rng.NextDouble() < 0.6) Add(Task.Decor);
            if (level >= 2 && !massive && rng.NextDouble() < 0.5)
            {
                Add(Task.Equip);
                j.broken = 1 + (rng.NextDouble() < 0.3 + def.level * 0.05 ? 1 : 0);
            }
            if (!massive && (rng.NextDouble() < 0.35 || loc == 2)) { Add(Task.Junk); j.junk = 1 + rng.Next(0, 3); }
            if (!massive && rng.NextDouble() < 0.3) { Add(Task.Rearrange); j.decorWanted = 1 + rng.Next(0, 3); }
            if (massive) Add(Task.Gravel); // the bed of a show tank is always vacuumed
            // gravel swap: a deep clean where the old bed goes and a new bag comes (not ponds, not the mega tank)
            if (level >= 3 && deep && !Locations.IsPond(loc) && loc != 11 && rng.NextDouble() < 0.3)
            {
                Add(Task.GravelSwap);
                t &= ~(1 << (int)Task.Gravel); // no point vacuuming gravel that's going in the bin
            }
            j.tasks = t;
            int nt = 0;
            for (int i = 0; i < (int)Task.Count; i++) if (j.Has((Task)i)) nt++;
            float area = 0; // rough tank size by location
            float[] areaBy = AreaBy;
            area = areaBy[Mathf.Clamp(loc, 0, areaBy.Length - 1)];
            bool venue = Locations.IsVenue(loc);
            j.fish = Mathf.Clamp(Mathf.RoundToInt(area * (venue ? 2.2f : 5f) + rng.Next(0, 4)), 3, venue ? 42 : 30);
            if (loc == 11) j.fish = 14;
            j.pay = Mathf.RoundToInt((60 + def.level * 58 + nt * 18 + area * 38) * (0.85f + (float)rng.NextDouble() * 0.3f)
                * (venue ? 1.5f : 1f));
            j.stars = Mathf.Clamp(def.level / 2 + 1, 1, 5);
            if (loc == 11)
            {
                j.pay = 6000;
                j.stars = 5;
                j.story = true;
                j.title = "THE LEVIATHAN TANK";
            }
            j.blurb = Blurb(loc, rng) + (j.Has(Task.GravelSwap) ? " They want a new floor in the tank: it came with the van." : "")
                + (j.broken > 0 ? " Something in there is broken, too." : "") + (j.junk > 0 ? " There is... stuff in the tank." : "")
                + (j.decorWanted > 0 ? " They ordered new decorations - they're in the van." : "");
            if (massive) ParkText(j);
            Scapes.Dress(j);
            return j;
        }

        static readonly string[] SetupTitles = { "Fresh Start", "Unboxing Day", "From Scratch", "The Empty Box", "New Tank Smell",
            "Some Assembly Required" };
        static readonly string[] SetupBlurbs =
        {
            "{0} bought a brand-new tank and has no idea what to do with it. Gravel, decor, gear and fish are all in the van.",
            "{0}'s new tank is just a glass box so far. Set it up properly: gravel first, then decor and gear, water, and the fish last.",
            "{0} ordered the full setup service. Everything is in the van. Make it look like a showroom tank.",
        };

        /// <summary>A setup job: the client's new tank is bare and dry; the van carries a gravel bag, the gear, decor
        /// and bagged fish. Pour gravel, decorate, install the gear, fill it with the right water, add the fish.</summary>
        public static JobOffer MakeSetup(int loc, System.Random rng)
        {
            var def = Locations.Def(loc);
            var j = new JobOffer { loc = loc, seed = rng.Next(1, 1000000), client = def.client, water = def.water };
            j.title = SetupTitles[rng.Next(SetupTitles.Length)];
            j.blurb = string.Format(SetupBlurbs[rng.Next(SetupBlurbs.Length)], def.client);
            j.tasks = (1 << (int)Task.Pour) | (1 << (int)Task.Rearrange) | (1 << (int)Task.Install) | (1 << (int)Task.Refill)
                | (1 << (int)Task.Stock) | (1 << (int)Task.GlassOut);
            j.dirt = 70; // fingerprints and dust from the delivery
            j.decorWanted = 2 + rng.Next(0, 3);
            float[] areaBy = AreaBy;
            float area = areaBy[Mathf.Clamp(loc, 0, areaBy.Length - 1)];
            j.fish = Mathf.Clamp(Mathf.RoundToInt(area * (Locations.IsVenue(loc) ? 1.4f : 3f) + rng.Next(1, 4)), 3,
                Locations.IsVenue(loc) ? 30
                    : 18);
            j.pay = Mathf.RoundToInt((120 + def.level * 80 + 6 * 26 + area * 55) * (0.9f + (float)rng.NextDouble() * 0.25f));
            j.stars = Mathf.Clamp(def.level / 2 + 1, 1, 5);
            return j;
        }

        // ------------------------------------------------------------------ night jobs
        public const int LakeLoc = 14, HeistLoc = 15;

        /// <summary>Tonight's offers (kind 1 = lake poaching, 2 = fish heist), the same on every peer for the day.</summary>
        public static JobOffer MakeNight(int kind, int day)
        {
            var rng = new System.Random(day * 977 + kind * 31);
            var j = new JobOffer { seed = rng.Next(1, 1000000), water = Water.Fresh, pay = 0 };
            if (kind == 1)
            {
                j.loc = LakeLoc;
                j.client = "Ranger Rick";
                j.stars = 2;
                j.title = new[] { "Moonlit Poaching", "Night Fishing (Illegal)", "The Ranger Never Sleeps",
                    "Something Fishy at the Lake" }[rng.Next(4)];
                j.blurb = "Moon Lake is a protected nature reserve, full of fish nobody is allowed to catch. Take a jet boat out, stop near bubbling water, cast your line and play the fish: the harder it fights, the rarer it is. A ranger patrols with a searchlight: stay out of the beam, or behind an island. If he spots you, he calls the police: get back to the van fast.";
                j.fish = 8 + rng.Next(0, 5);
                j.tasks = (1 << (int)Task.Poach) | (1 << (int)Task.Getaway);
            }
            else
            {
                j.loc = HeistLoc;
                j.client = "Lady Goldfinch";
                j.stars = 3;
                j.title = new[] { "The Goldfinch Job", "Ocean's Fish-teen", "Heist at Villa Goldfinch",
                    "Grand Theft Aquarium" }[rng.Next(4)];
                // (her tank is full of water: nothing that belongs into a terrarium)
                var prize =
                    FishDB.All.FindAll(s => s.critter == null && s.water != Water.Salt && s.cat == FishCat.Normal && (int)s.rarity >= 2
                        && s.rarity != Rarity.Legendary);
                var p = prize.Count > 0 ? prize[rng.Next(prize.Count)] : FishDB.All[0];
                j.fish = p.id; // the prize fish species
                j.blurb = "Lady Goldfinch and her butler Jenkins are still up, pottering round the villa, and every door is locked. Her tank holds a "
                    + p.name + " worth $" + p.price
                    + ", and plenty more. Get in: ring the doorbell [E] to lure one of them out front (the door stays open behind them), pick the garden door's lock [Hold E] (quiet, if nobody is in the kitchen), or kick a door in [Hold F] (the whole house hears it). Net the fish, pocket them [F] or drop them in your bucket of water (one waits at your feet). Crouch [Ctrl] inside. Anyone who sees you in the house calls the police.";
                j.tasks = (1 << (int)Task.Heist) | (1 << (int)Task.Getaway);
            }
            return j;
        }

        static string Blurb(int loc, System.Random rng)
        {
            string[][] b =
            {
                new[] { "" },
                new[] { "Edna says the fish keep winking at her. She'd like them to see clearly again.",
                    "Edna's goldfish are older than most of her furniture. Treat them gently." },
                new[] { "Kevin hasn't seen the bottom of his tank since he moved in.",
                    "The tank smells like an energy drink. Please investigate." },
                new[] { "Dr. Molar wants a sparkling tank to distract the patients from the drilling.",
                    "Patients complained that the tank 'looks like my teeth'." },
                new[] { "Three kids, two tanks, zero responsibility.", "Mrs. Pemberton found a crayon in the filter. Then another." },
                new[] { "Chef Takumi insists these fish are decorative. The fish are not convinced.",
                    "The reef tank must be spotless before dinner service." },
                new[] { "Lady Goldfinch's fish are worth more than your van. Don't drop them.",
                    "Only the finest algae grows here, apparently." },
                new[] { "Dr. Kraken needs the containment tanks cleaned. Do not tap the glass.",
                    "Some of these specimens bite. Some of them THINK." },
                new[] { "Three huge breeding tanks covered in industrial-grade gunk.",
                    "BigFin needs the tanks turned around before the next batch." },
                new[] { "The public reef display looks like soup. Visitors are filing complaints.",
                    "The Oceanarium's showpiece tank needs a professional touch." },
                new[] { "Strange lights in the lighthouse tank at night. The pay is... old coins?",
                    "Someone (or something) requested a tank cleaning. The letter was wet." },
                new[] { "Gillbert Sharkowitz challenges you: clean the legendary Splashtopia mega tank and the debt is history." },
                new[] { "Dave wants the pond spotless before Saturday's barbecue. The gnomes have been 'supervising' it for years.",
                    "The Hendersons' pond turned into pea soup. Dave suspects the neighbour's cat. The cat suspects Dave." },
                new[] { "Mrs. Tanaka's koi have lived in this garden for decades. Be calm. Be gentle. Be quick.",
                    "The koi garden needs a deep clean before the tea ceremony. The lanterns are watching." },
                new[] { "" },
                new[] { "" },
                new[] { "Baroness Castellane holds a ball on Saturday. The six-metre tank in the marble hall must shine like the chandeliers. Do not touch the library.",
                    "The Baroness's grand tank has a bus-length front pane and a round column tank in the hall. The butler has polished everything else twice." },
                new[] { "The zoo's Flooded Forest tank is the size of a garage. School trips start at nine: the visitors will be watching.",
                    "Keeper Moss wants every tank in the rainforest house spotless before the zoo's open day. Mind the kids." },
                new[] { "Tanks as big as houses, cut into solid rock, thousands of visitors, one cleaning crew: you. Mind your head on the dripstones.",
                    "The TV crew comes at noon and the director wants to see clear through to the other side. Mind the whale shark, it has right of way." },
            };
            var arr = b[Mathf.Clamp(loc, 0, b.Length - 1)];
            return arr[rng.Next(arr.Length)];
        }

        public static void GenerateBoard(Meta m, System.Random rng)
        {
            m.board.Clear();
            m.active = -1;
            if (m.job != null) { m.board.Add(m.job); m.active = 0; }
            if (!m.tutorialDone)
            {
                if (m.job == null) m.board.Add(Make(1, rng, 1, true));
                return;
            }
            int level = m.Level;
            var unlocked = new List<int>();
            for (int l = 1; l <= 10; l++) if (Locations.Def(l).level <= level) unlocked.Add(l);
            // ponds and the big venues slot in by level (the board favours the newest unlocks)
            foreach (int l in new[] { 12, 13, 16, 17, 18 })
            {
                if (Locations.Def(l).level > level) continue;
                int at = unlocked.FindIndex(u => Locations.Def(u).level > Locations.Def(l).level);
                unlocked.Insert(at < 0 ? unlocked.Count : at, l);
            }
            int n = Mathf.Clamp(3 + level / 3, 3, 6);
            for (int i = 0; i < n; i++)
            {
                // bias towards the newest unlocks
                int idx = unlocked.Count - 1
                    - Mathf.Min(unlocked.Count - 1, (int)(System.Math.Pow(rng.NextDouble(), 1.6) * unlocked.Count));
                int at = unlocked[Mathf.Clamp(idx, 0, unlocked.Count - 1)];
                m.board.Add(level >= 2 && TerraJobs.Can(at) && rng.NextDouble() < 0.35 ? TerraJobs.Make(at, rng, level)
                    : Make(at, rng, level));
            }
            // somebody always keeps something with legs
            var dry = level >= 2 ? unlocked.FindAll(TerraJobs.Can) : new List<int>();
            if (dry.Count > 0)
            {
                if (!m.board.Exists(b => b.water == Water.Land && b != m.job))
                    m.board.Insert(Mathf.Min(1, m.board.Count), TerraJobs.Make(dry[Mathf.Max(0, dry.Count - 1 - rng.Next(3))], rng, level));
                Story.Scales(m);
                // and from level 3 on: half land, half water
                if (level >= 3 && !m.board.Exists(b => b.Viv && b != m.job) && ((m.story & 512) == 0 || rng.NextDouble() < 0.65))
                {
                    m.board.Insert(Mathf.Min(2, m.board.Count),
                        TerraJobs.MakeViv(dry[Mathf.Max(0, dry.Count - 1 - rng.Next(4))], rng, level));
                    Story.Shores(m);
                }
            }
            // now and then a client wants a brand-new tank set up from scratch
            if (level >= 2 && rng.NextDouble() < 0.5)
            {
                var setupLocs = unlocked.FindAll(l => !Locations.IsPond(l) && l != 11 && !Locations.Massive(l));
                if (setupLocs.Count > 0)
                {
                    int at = setupLocs[rng.Next(setupLocs.Count)];
                    m.board.Insert(Mathf.Min(1, m.board.Count), TerraJobs.Can(at) && rng.NextDouble() < 0.45
                        ? level >= 4 && rng.NextDouble() < 0.4 ? TerraJobs.MakeViv(at, rng, level, true) : TerraJobs.MakeSetup(at, rng)
                        : MakeSetup(at, rng));
                }
            }
            VetJobs.Board(m, rng, level);
            if (m.debt <= 0 && m.ended == 0) m.board.Insert(0, Make(11, rng, level));
            Wishes.Dress(m);
            Story.Dreams(m);
        }
    }

    public static class Story
    {
        public static void Intro()
        {
            var m = Meta.I;
            m.AddMsg("AquaCorp (Gillbert Sharkowitz)",
                "Congratulations on inheriting Barnaby's Bubbles! Unfortunately, so did his debt: $25,000 to AquaCorp. Pay it off, or the shop becomes my 47th AquaCorp MegaStore. Sincerely, Gillbert. P.S. I have a very big tank.");
            m.AddMsg("Great-Uncle Barnaby",
                "Kiddo! If you're reading this I'm off sailing forever (don't worry about me, I have snacks). The shop is yours. Clean tanks, save fish, make people happy. And NEVER let Sharkowitz get the shop. Your first client is Grandma Edna - she's a sweetheart. Open the phone with TAB, pick the job, then hop in the van. - B.");
            m.AddMsg("Great-Uncle Barnaby",
                "P.S. The little tank's filter conked out. It's by the delivery door. Carry it to the REPAIR BENCH in the back (E), fix it, then look at the tank and press E to install it. There's a Spare Parts Kit in stock.");
            m.AddMsg("Great-Uncle Barnaby",
                "P.P.S. The van has a water trailer hitched on the back: GREEN hose = fresh water, BLUE hose = salt. Grab one off its reel (E) and drag it to the tank. And put some elbow into the scrubbing - a sponge only cleans if YOU move it!");
            m.story = 1;
        }

        /// <summary>The terrarium shop says hello, once, as soon as the first terrarium jobs turn up.</summary>
        public static void Scales(Meta m)
        {
            if ((m.story & 256) != 0) return;
            m.story |= 256;
            m.AddMsg("Juno (Scales & Tails)",
                "Hi neighbour! I run Scales & Tails, the new shop on the corner of the Mega Mart car park: terrariums, lizards, snakes, tortoises, frogs. My customers need cleaners, so I gave them your number. Three things to know: no water (put the animals into the CARRIER, not the bucket), warm them with a HEAT LAMP, and keep the damp right with your new SPRAY BOTTLE or a rain system. Every animal tells you what it wants in the Fishdex. And pick up the droppings, please.");
        }

        /// <summary>The second letter from the shop: vivariums, once, with the first job that has one.</summary>
        public static void Shores(Meta m)
        {
            if ((m.story & 512) != 0) return;
            m.story |= 512;
            m.AddMsg("Juno (Scales & Tails)",
                "It's me again! Forget what I said about no water. Some of my customers have a VIVARIUM: land on one side, a pool on the other, one roof. The rules: legs go into the CARRIER, fins go into the BUCKET, then change the pool with your hoses (mangroves want the SALT hose, the rest wants fresh). A POOL PUMP keeps it clear and makes the waterfalls run. And if you build your own: ask who gets along BEFORE you put them together. Crabs and shrimp? Friends. Newts and other people's frogs? Never. The tank card tells you who is sulking.");
        }

        /// <summary>The first dream tank and the first twist on the board each get a letter (story bits: 1024 to 4096 are the vet's).</summary>
        public static void Dreams(Meta m)
        {
            if ((m.story & 8192) == 0 && m.board.Exists(j => j.wish > 0))
            {
                m.story |= 8192;
                m.AddMsg("Dispatch",
                    "New trend: DREAM TANKS. Clients name a theme and order the pieces; the boxes are in the van. Not everything in there fits, they order at night. Pick what suits the theme, spread it out, tall ones to the back. The better it looks, the bigger the tip!");
            }
            if ((m.story & 16384) == 0 && m.board.Exists(j => j.twist != Twist.None))
            {
                m.story |= 16384;
                m.AddMsg("Dispatch",
                    "Heads up: some of the new jobs are... special. Rush jobs, VIP fish, fish on the carpet, flooded living rooms. The job card tells you. They pay extra if you keep your nerve.");
            }
        }

        public static void OnNewDay()
        {
            var m = Meta.I;
            if (m.day == 3)
                m.AddMsg("AquaCorp (Gillbert Sharkowitz)",
                    "Day 3 and the debt is still $" + m.debt + ". Tick tock. AquaCorp never sleeps. (I do, but in a shark-shaped bed.)");
            if (m.day == 5)
                m.AddMsg("Great-Uncle Barnaby",
                    "Tip from the high seas: broken filters and heaters can be fixed at the repair bench in the back. Buy Spare Parts Kits, fix them, then sell or use them!");
            if (m.day == 8)
                m.AddMsg("Coral (Fish Fan Forum)",
                    "Have you seen the Fishdex? I heard there are fish out there wearing TOP HATS. And one that's just... a loaf of bread??");
            if (m.day % 7 == 0 && m.debt > 0)
                m.AddMsg("AquaCorp (Gillbert Sharkowitz)",
                    "Weekly reminder: you owe me $" + m.debt + ". My lawyers are piranhas. Literally. Pay via the Bank app.");
        }

        public static void OnJobDone(JobOffer j, int stars)
        {
            var m = Meta.I;
            if (m.jobsDone == 1)
                m.AddMsg("Grandma Edna",
                    "Thank you dearie! Mr. Bubbles hasn't looked this happy since 1994. I told all my friends at bingo about you!");
            if (m.jobsDone == 3)
                m.AddMsg("Great-Uncle Barnaby",
                    "Word travels fast! Your shop's display tanks sell fish while you're out on jobs. Keep them clean and decorated - shoppers love that.");
            if (m.Level >= 3 && (m.story & 2) == 0)
            {
                m.story |= 2;
                m.AddMsg("Dispatch",
                    "You're getting famous! Saltwater clients are calling. Remember: saltwater tanks need Sea Salt Mix when you refill them. Use the blue SALT hose on the water trailer!");
            }
            if (m.Level >= 5 && (m.story & 4) == 0)
            {
                m.story |= 4;
                m.AddMsg("Dr. Kraken",
                    "I have... specimens. They need a cleaner who doesn't ask questions. Or scream. Mostly the screaming.");
            }
            if (m.Level >= 7 && (m.story & 8) == 0)
            {
                m.story |= 8;
                m.AddMsg("AquaCorp (Gillbert Sharkowitz)",
                    "So, the little shop is doing well. Pay off the debt and I'll give you a shot at MY tank at Splashtopia. Nobody has ever cleaned it. Nobody has ever come BACK.");
            }
            if (m.Level >= Locations.Def(16).level && (m.story & 32) == 0)
            {
                m.story |= 32;
                m.AddMsg("Baroness Castellane",
                    "Darling, Lady Goldfinch simply raves about you. I have a tank in the marble hall that is longer than a bus. Come and make it sparkle before my ball. The job is on your board.");
            }
            if (m.Level >= Locations.Def(17).level && (m.story & 64) == 0)
            {
                m.story |= 64;
                m.AddMsg("Keeper Moss (Wildwood Zoo)",
                    "Hi! The zoo's rainforest house has a flooded forest tank the size of a garage, and our cleaner ran off with a capybara. You come recommended. Interested?");
            }
            if (m.Level >= Locations.Def(18).level && (m.story & 128) == 0)
            {
                m.story |= 128;
                m.AddMsg("Director Marlow (Sea Life Bay)",
                    "We run the biggest aquarium on the coast: a whole mountain full of water, down on Coast Road. One tank in there holds 6 million litres. My divers clean them from the inside. I hear you don't mind getting wet.");
            }
            if (j.loc == 11 && stars < 3)
            {
                m.AddMsg("AquaCorp (Gillbert Sharkowitz)",
                    "HA! You call THAT clean? The Leviathan Guppy can't even see its own reflection. The deal stands until my tank SPARKLES. The job is back on your board.");
                if (World.I != null)
                    World.I.S_Popup("NOT GOOD ENOUGH",
                        "Sharkowitz inspects the mega tank with a monocle and a sneer.\n<b>You need at least 3 stars to win the shop for good.</b>\nThe Splashtopia job is back on your board: try again!");
            }
            else if (j.loc == 11)
            {
                m.ended = 1;
                m.AddMsg("Great-Uncle Barnaby",
                    "You did it, kiddo! Sharkowitz is speechless, the Leviathan Guppy is sparkling and the shop is free! I'm so proud I fell off my boat. Keep cleaning - the fish need you.");
                if (World.I != null)
                    World.I.S_Popup("THE END (or is it?)",
                        "The Leviathan Guppy blinks at you through the sparkling glass.\nGillbert Sharkowitz tears up the debt contract and mutters something about 'retiring to a nice puddle'.\n\n<b>Barnaby's Bubbles is officially yours.</b>\n\nThanks for playing TANK FLIPPERS!\nYou can keep playing: more jobs, more fish, more Fishdex entries.");
            }
        }

        public static void OnDebtPaid()
        {
            var m = Meta.I;
            if (m.debt <= 0 && (m.story & 16) == 0)
            {
                m.story |= 16;
                m.AddMsg("AquaCorp (Gillbert Sharkowitz)",
                    "Paid in full?! Impossible! ...Fine. A deal is a deal. But if you want the shop to be truly FREE of AquaCorp forever, clean my Splashtopia mega tank. The job is on your board. Good luck. You'll need it."
                        +
                        (m.Level < Locations.Def(11).level
                            ? " (I don't let amateurs near my Leviathan. Come back when you're LEVEL " + Locations.Def(11).level + ".)"
                            : ""));
                Jobs.GenerateBoard(m, new System.Random(m.day * 99));
            }
        }

        public static string CustomerLine(JobOffer j, System.Random rng)
        {
            if (j.Ill != Ailment.None && rng.NextDouble() < 0.7) return VetJobs.Line(j, rng);
            if (j.water == Water.Land) return TerraJobs.Line(j, rng);
            string[][] lines =
            {
                new[] { "" },
                new[] { "Would you like a biscuit, dear?", "Mr. Bubbles is 31 now. He likes jazz.", "Careful with my babies!",
                    "In my day we cleaned tanks with a toothbrush and spite." },
                new[] { "Dude, I swear it wasn't that dirty last semester.", "Is that my sock? I've been looking for that.",
                    "Can you also clean my room? Kidding. Unless...?" },
                new[] { "Please hurry, my 3 o'clock is terrified.", "Floss daily. Fish too.",
                    "The fish have better teeth than my patients." },
                new[] { "Kids! Stop tapping the glass!", "Is it normal for the fish to have crayon in them?",
                    "Please don't tell my husband how much this costs." },
                new[] { "The fish are for LOOKING at. Mostly.", "Please be quick, dinner service starts soon.",
                    "Do NOT tell them what tonight's special is." },
                new[] { "Each of those fish costs more than your car.", "Mind the statues. And the carpets. And the fish.",
                    "Darling, I simply cannot look at algae." },
                new[] { "Don't touch the green one. Or the purple one. Actually don't touch anything.",
                    "Mwahaha! I mean... thank you for coming.", "If it speaks to you, don't answer." },
                new[] { "Muck in, muck out. That's farming.", "Those tanks haven't been cleaned since the last lunar eclipse.",
                    "Mind your boots." },
                new[] { "Hundreds of visitors will see this tank. No pressure.", "Smile! The crowd is watching.",
                    "We had a cleaner before. He's in the tank now. Kidding!" },
                new[] { "...", "The tide... remembers...", "*ghostly bubbling*" },
                new[] { "Nobody has ever cleaned this tank. NOBODY.", "The Leviathan Guppy doesn't like strangers.",
                    "If you fail, the shop is MINE." },
                new[] { "Want a burger? No? More for me.", "Careful, Gerald the gnome is very sensitive.",
                    "I just throw bread in. Is that bad? That's bad, isn't it.", "The kids named every fish 'Goldie'. All of them." },
                new[] { "Slowly. Koi feel your hurry.", "That one is older than my house.", "A clean pond is a clear mind.",
                    "Please do not step on the moss." },
                new[] { "..." },
                new[] { "..." },
                new[] { "Do mind the marble, darling.", "The ball is on Saturday. The tank must outshine the chandeliers.",
                    "My late husband bought that tank instead of a yacht. I approved.", "Jenkins! Tea for the fish person." },
                new[] { "Please don't tap the glass. Kids! Don't tap the glass!", "The arapaima is called Bernard. Say hello to Bernard.",
                    "We had a school trip of ninety this morning. Ninety.", "If a capybara wanders in, just ignore it." },
                new[] { "Three hundred thousand litres. Nobody panic.", "The sharks are perfectly friendly. Mostly.",
                    "Use the gallery for the top of the glass.", "The TV crew arrives at four. No pressure." },
            };
            var arr = lines[Mathf.Clamp(j.loc, 0, lines.Length - 1)];
            return arr[rng.Next(arr.Length)];
        }
    }
}

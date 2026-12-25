using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Treatment jobs (docs/VET.md): Dr. Gill, the vet, sends the crew to sick animals. Unlocked by level, one kind of home after
    /// the other: aquariums, then terrariums, then vivariums. The illness rides along in the offer's task bits (<see
    /// cref="Shift"/>).</summary>
    public static class VetJobs
    {
        /// <summary>From which level the vet calls about fish, reptiles and amphibians.</summary>
        public static readonly int[] Levels = { 8, 9, 10 };
        public static readonly string[] Homes = { "aquariums", "terrariums", "vivariums" };
        /// <summary>Where the number of the illness sits in <see cref="JobOffer.tasks"/>.</summary>
        public const int Shift = 24;
        const int StoryBit = 1024; // (and the two after it: which of the three letters has been sent)

        /// <summary>Clients with an ordinary freshwater tank.</summary>
        static readonly int[] Aquariums = { 1, 2, 3, 4, 6, 8 };

        /// <summary>How many of the three kinds are open at this level.</summary>
        public static int Open(int level)
        {
            int n = 0;
            foreach (int l in Levels) if (level >= l) n++;
            return n;
        }

        /// <summary>For the job-complete card: what the new level opened up.</summary>
        public static string News(int oldLevel, int level)
        {
            string s = "";
            for (int i = 0; i < Levels.Length; i++)
                if (oldLevel < Levels[i] && level >= Levels[i])
                    s += "\n<color=#7fe8dc>NEW: treatment jobs for " + Homes[i] + ". Dr. Gill will be in touch.</color>";
            return s;
        }

        static readonly Dictionary<Ailment, string[]> Titles = new Dictionary<Ailment, string[]>
        {
            { Ailment.Ich, new[] { "Salt and Vinegar Fish", "Spots Before Their Eyes", "Not a Leopard Guppy" } },
            { Ailment.FinRot, new[] { "Frayed at the Edges", "Fins Aren't What They Used to Be", "Moths in the Fish" } },
            { Ailment.Bone, new[] { "Weak at the Knees", "No Bones About It", "Out of Climbing Order" } },
            { Ailment.Shed, new[] { "Stuck in Last Year's Skin", "Nothing Else to Wear", "The Coat Won't Come Off" } },
            { Ailment.Fungus, new[] { "There's a Fungus Among Us", "Frog in Need", "Something Fuzzy" } },
            { Ailment.RedLeg, new[] { "Red Legs, Blue Mood", "Hop, Interrupted", "Too Tired to Croak" } },
        };
        static readonly Dictionary<Ailment, string[]> Blurbs = new Dictionary<Ailment, string[]>
        {
            { Ailment.Ich,
                new[] { "\"They look like somebody salted them.\" {0} is worried, and the fish keep scratching themselves on the castle.",
                    "{0} counted the white dots until there were too many. The fish breathe fast and rub against everything." } },
            { Ailment.FinRot, new[] { "The fins in {0}'s tank get shorter every day, and the water looks like weak tea.",
                "\"It started with one frayed tail.\" {0} hasn't changed the water in a while. A long while." } },
            { Ailment.Bone,
                new[] { "{0}'s little one used to climb everything. Now it trembles and stays on the floor, and the UV light "
                        + "has been off for months.",
                    "Swollen legs, no strength. {0} thought that lamp was only for show." } },
            { Ailment.Shed, new[] { "The old skin came off halfway and stayed there. {0} wanted to pull. Dr. Gill said: DON'T.",
                "{0} has a pet in rags. It's bone dry in there, and the skin won't let go." } },
            { Ailment.Fungus,
                new[] { "Fuzzy patches on frog skin: {0} did the right thing and called at once. "
                        + "Somebody should have picked up in there, too.",
                    "The frogs in {0}'s vivarium peel and peel. Dr. Gill sounded serious on the phone." } },
            { Ailment.RedLeg,
                new[] { "Red bellies, red legs, and nobody hops any more. The pool in {0}'s vivarium smells like a pond in August.",
                    "{0} thought red was their summer colour. It isn't. The pool hasn't seen fresh water since spring." } },
        };
        static readonly Dictionary<Patient, string[]> Lines = new Dictionary<Patient, string[]>
        {
            { Patient.Fish, new[] { "Will they be all right?", "I sang to them. It didn't help.", "Is it catching? For people, I mean.",
                "Did I do that? Be honest. No, don't." } },
            { Patient.Reptile, new[] { "It looked at me so sadly this morning.", "Be gentle, please. It's had a week.",
                "It didn't even try to bite me. THAT's how ill it is.",
                "The man at the store said the lamp was optional!" } },
            { Patient.Amphibian,
                new[] { "They used to sing at night. Now I can't sleep.", "I washed my hands. Should I have washed my hands?",
                    "Don't kiss them. Doctor's orders.",
                    "That one is called Doug. Please save Doug." } },
        };

        public static string Line(JobOffer j, System.Random r)
        {
            var a = Lines[Ailments.Get(j.Ill).who];
            return a[r.Next(a.Length)];
        }

        static T Any<T>(IList<T> l, System.Random rng) => l[rng.Next(l.Count)];

        /// <summary>A treatment job for an aquarium (0), a terrarium (1) or a vivarium (2).</summary>
        public static JobOffer Make(int home, System.Random rng, int level, Ailment ask = Ailment.None, int at = 0)
        {
            var ill = ask != Ailment.None ? ask : (Ailment)(1 + home * 2 + rng.Next(2));
            home = ((int)ill - 1) / 2;
            var places = new List<int>();
            foreach (int l in home == 0 ? Aquariums : TerraJobs.Places)
                if (Locations.Def(l).level <= level && (at == 0 || l == at) && !(l == 1 && ill == Ailment.Shed)) // (Edna's tortoise)
                    places.Add(l);
            if (places.Count == 0) places.Add(home == 0 ? 4 : 3);
            var j = new JobOffer { water = home == 0 ? Water.Fresh : Water.Land };
            // the seed decides about the landscape in the tank: try until patients of the right kind can live there
            for (int tries = 0; tries < 80; tries++)
            {
                j.loc = Any(places, rng);
                j.seed = rng.Next(1, 1000000);
                j.tasks = (int)ill << Shift | (home == 2 ? Scapes.VivBit | Scapes.JobBit : 0);
                if (home == 0 || home == 1 && (ill == Ailment.Bone || TerraJobs.BiomeOf(j) != Biome.Desert) || home == 2 && Tenants(j) > 1)
                    break;
            }
            foreach (var t in Orders(ill)) j.tasks |= 1 << (int)t;
            // some of the ordinary tanks are finished landscapes, too
            if (home < 2 && rng.NextDouble() < 0.5)
            {
                j.tasks |= Scapes.JobBit;
                if (Scapes.For(j) < 0) j.tasks &= ~Scapes.JobBit;
            }
            var def = Locations.Def(j.loc);
            float area = Jobs.Area(j.loc);
            j.client = def.client;
            j.dirt = Mathf.Clamp(80 + def.level * 9 + rng.Next(-15, 25), 60, 170);
            j.junk = j.Has(Task.Junk) ? 2 + rng.Next(0, 3) : 0;
            j.broken = ill == Ailment.Bone ? 1 : 0;
            j.fish = home == 0 ? Mathf.Clamp(Mathf.RoundToInt(area * 4.5f + rng.Next(0, 3)), 3, 22)
                : home == 1 ? Mathf.Clamp(Mathf.RoundToInt(area + rng.Next(0, 2)), 1, 5)
                : Scapes.All[Scapes.For(j)].fish.Length + (j.loc <= 3 ? 0 : 2);
            j.stars = Mathf.Clamp(level / 3 + 1, 3, 5);
            j.pay = Mathf.RoundToInt(
                (160 + level * 48 + def.level * 34 + home * 60 + area * 45) * (0.92f + (float)rng.NextDouble() * 0.26f));
            j.title = Any(Titles[ill], rng);
            j.blurb = string.Format(Any(Blurbs[ill], rng), def.client) + " The vet's case is by the van.";
            return j;
        }

        /// <summary>What there is to do besides treating the patients: always the cause, and a little of the usual.</summary>
        static Task[] Orders(Ailment a)
        {
            switch (a)
            {
                case Ailment.Ich: return new[] { Task.Treat, Task.Gravel, Task.GlassIn, Task.GlassOut };
                case Ailment.FinRot: return new[] { Task.Treat, Task.WaterChange, Task.GlassIn, Task.Decor };
                case Ailment.Bone: return new[] { Task.Treat, Task.Equip, Task.GlassIn, Task.GlassOut, Task.Junk };
                case Ailment.Shed: return new[] { Task.Treat, Task.Climate, Task.GlassIn, Task.Junk };
                case Ailment.Fungus: return new[] { Task.Treat, Task.Junk, Task.Climate, Task.GlassIn };
                default: return new[] { Task.Treat, Task.WaterChange, Task.GlassIn, Task.Junk };
            }
        }

        /// <summary>How many of a finished vivarium's tenants could have this job's illness.</summary>
        static int Tenants(JobOffer j)
        {
            int k = Scapes.For(j), n = 0;
            if (k < 0) return 0;
            foreach (var who in Scapes.All[k].fish) if (Ailments.Fits(j.Ill, FishDB.ByName(who))) n++;
            return n;
        }

        /// <summary>The day's treatment job on the board: each new kind comes with a letter and is there the first day, afterwards most
        /// days have one.</summary>
        public static void Board(Meta m, System.Random rng, int level)
        {
            int open = Open(level);
            if (open == 0) return;
            for (int i = 0; i < open; i++)
                if ((m.story & StoryBit << i) == 0)
                {
                    m.story |= StoryBit << i;
                    m.AddMsg("Dr. Gill (Vet)", Letters[i]);
                    m.board.Insert(Mathf.Min(1, m.board.Count), Make(i, rng, level));
                    return;
                }
            if (rng.NextDouble() < 0.75) m.board.Insert(Mathf.Min(1, m.board.Count), Make(rng.Next(open), rng, level));
        }

        static readonly string[] Letters =
        {
            "Dr. Gill here, animal doctor. Yes, like the tonic. I have more patients than hands, and you have a van and clean "
                + "fingernails. From today you get my TREATMENT JOBS: look at the sick fish [Hold E], take the right bottle out of my "
                + "case and pour it in. Then put right what made them ill, or it all starts again. The chart in the lid tells you which "
                + "bottle is for what.",
            "Dr. Gill again. No fish has complained about you, so now it's REPTILES. The bottles for them don't go into the water, "
                + "there is none: you treat them one by one. If one trembles, look at the lamp. If one wears yesterday's skin, look at "
                + "the humidity. And never, ever pull at the skin.",
            "It's Dr. Gill. The hard cases now: AMPHIBIANS. A frog breathes and drinks through its skin, so skin trouble is serious"
                + " trouble. You'll find them in vivariums, half land, half water. Keep the pool clean and pick up after them, that's "
                + "half the cure. I'd do it myself, but Doug the toad and I don't talk.",
        };
    }

    public partial class World
    {
        /// <summary>Who lives in a terrarium the vet was called to: one kind that can have the illness and fits into the tank.</summary>
        static List<FishSpecies> VetFolk(System.Random rng, Biome b, Vector3 size, int maxR, Ailment ill)
        {
            var pool = new List<FishSpecies>();
            foreach (var s in FishDB.All)
                if (s.critter != null && s.critter.pool == Water.None && s.cat == FishCat.Normal && s.critter.biome == b
                    && Ailments.Fits(ill, s)
                    && (int)s.rarity <= Mathf.Max(1, maxR) && s.length <= Mathf.Max(0.24f, size.x * 0.6f))
                    pool.Add(s);
            return pool.Count == 0 ? null : new List<FishSpecies> { pool[rng.Next(pool.Count)] };
        }
    }
}

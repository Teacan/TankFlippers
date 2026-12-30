using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Terrarium jobs: the same clients as ever keep lizards, snakes, tortoises and frogs too. One climate per job (all its
    /// tanks), no water to drain; instead the climate has to be right again and somebody has to pick up the droppings.</summary>
    public static class TerraJobs
    {
        /// <summary>Places whose tanks can be terrariums (no ponds, no sushi bar, no show tanks as big as a bus: a gecko gets lost in
        /// there).</summary>
        public static readonly int[] Places = { 1, 2, 3, 4, 6, 7, 17 };

        /// <summary>Square metres of terrarium (the zoo has houses of their own for them).</summary>
        static float Area(int loc, bool viv = false) => loc != 17 ? Jobs.Area(loc) : viv ? 2.4f : 10f;
        public static bool Can(int loc) => System.Array.IndexOf(Places, loc) >= 0;

        public static Biome BiomeOf(JobOffer j)
        {
            if (j.Viv)
            {
                int k = Scapes.For(j);
                if (k >= 0) return Scapes.All[k].biome;
            }
            var r = new System.Random(j.seed * 13 + 5);
            if (j.loc == 1) return Biome.Woodland; // (Edna has a tortoise, not a dragon)
            return (Biome)r.Next(3);
        }

        static string Zone(Biome b) => b == Biome.Desert ? "a desert" : b == Biome.Woodland ? "a woodland" : "a rainforest";

        static readonly Dictionary<int, string[]> Titles = new Dictionary<int, string[]>
        {
            { 1, new[] { "Older Than Edna", "The Tortoise at Number One", "Speedy Needs a Bath" } },
            { 2, new[] { "There's Something in the Dorm", "No Pets Allowed (Shh)", "Roommate with Scales" } },
            { 3, new[] { "Open Wide, Little Dragon", "Scale and Polish", "Tooth, Claw and Glass" } },
            { 4, new[] { "Mum, He's Out Again!", "Who Fed Him Pizza?", "Show and Tell Emergency" } },
            { 6, new[] { "Dragons for Lady Goldfinch", "Cold Blood, Old Money", "The Orangery Wing" } },
            { 7, new[] { "Cold-Blooded Research", "Specimen 12 Is Shedding", "Do Not Lick the Specimens" } },
            { 17, new[] { "Dragon Day at the Zoo", "The Terrarium House Reopens", "Lizards Before Lunch", "Night Shift at Noon" } },
        };
        static readonly Dictionary<int, string[]> Blurbs = new Dictionary<int, string[]>
        {
            { 1, new[] { "Edna's tortoise has outlived three husbands and two carpets. He deserves a clean home.",
                "Edna inherited a terrarium from the lady next door. She thought it was a very quiet aquarium." } },
            { 2, new[] { "Kevin swears it's a plant. The plant has eyes, and its glass is filthy.",
                "Kevin's roommate has four legs and never does the dishes. The housing inspector comes tomorrow." } },
            { 3, new[] { "Dr. Molar swapped the fish for something with teeth. The patients are staring at the smears on the glass.",
                "A pet that sheds in the waiting room calms nobody. Please tidy up its home." } },
            { 4, new[] { "The kids promised to look after it. That was in spring.",
                "Mrs. Pemberton found out where the smell comes from. She would like it gone before dinner." } },
            { 6, new[] { "Lady Goldfinch's terrariums came from an expedition. So did the dirt, it seems.",
                "Jenkins refuses to go near the glass. Something in there winked at him." } },
            { 7, new[] { "Dr. Kraken now studies animals that breathe air. Mostly. Wear gloves.",
                "One of them glows, one of them hums and the glass is opaque. The doctor blames the budget." } },
            { 17, new[] { "The Terrarium House opens at ten, and nobody can see the dragons. They can see us, and they are not impressed.",
                "Keeper Moss swears the glass was clear before the school trip. All four hundred noses of it." } },
        };
        static readonly string[] SetupTitles = { "A Desert in the Living Room", "Some Rain Required", "Home, Sweet Habitat",
            "Bare Glass, Big Plans", "Jungle in a Box" };
        static readonly string[] SetupBlurbs =
        {
            "{0} bought an empty terrarium and wants {1} in it. Floor, wall, lamps, decor and animals are all in the van.",
            "{0} would like {1} behind glass, ready to live in: floor first, then the wall, decor and lamps. Get the climate right, and let the animals in last.",
        };

        public static string Text(JobOffer j, Dictionary<int, string[]> from, System.Random r)
        {
            var a = from.TryGetValue(j.loc, out var x) ? x : from[4];
            return a[r.Next(a.Length)];
        }

        public static JobOffer Make(int loc, System.Random rng, int level)
        {
            var def = Locations.Def(loc);
            var j = new JobOffer { loc = loc, seed = rng.Next(1, 1000000), client = def.client, water = Water.Land };
            var biome = BiomeOf(j);
            j.title = Text(j, Titles, rng);
            int t = 0;
            void Add(Task x) { t |= 1 << (int)x; }
            j.dirt = Mathf.Clamp(105 + def.level * 11 + rng.Next(-20, 35), 60, 220);
            Add(Task.GlassIn);
            Add(Task.GlassOut);
            Add(Task.Climate);
            bool deep = rng.NextDouble() < 0.6;
            if (deep) { Add(Task.Catch); Add(Task.Return); }
            Add(Task.Junk);
            j.junk = 2 + rng.Next(0, 3);
            if (rng.NextDouble() < 0.6) Add(Task.Decor);
            // a desert is cold without its lamp; the forests are mostly just dried out
            if (biome == Biome.Desert || rng.NextDouble() < 0.4)
            {
                Add(Task.Equip);
                j.broken = 1 + (rng.NextDouble() < 0.25 + def.level * 0.04 ? 1 : 0);
            }
            if (rng.NextDouble() < 0.3) { Add(Task.Rearrange); j.decorWanted = 1 + rng.Next(0, 3); }
            if (level >= 3 && deep && rng.NextDouble() < 0.35) Add(Task.GravelSwap);
            else if (j.dirt > 100 || rng.NextDouble() < 0.5) Add(Task.Gravel);
            j.tasks = t;
            int nt = 0;
            for (int i = 0; i < (int)Task.Count; i++) if (j.Has((Task)i)) nt++;
            float area = Area(loc);
            bool venue = Locations.IsVenue(loc);
            j.fish = Mathf.Clamp(Mathf.RoundToInt(area * (venue ? 0.6f : 1.3f) + rng.Next(0, 3)), 1, venue ? 12 : 7);
            j.pay = Mathf.RoundToInt((75 + def.level * 60 + nt * 20 + area * 42) * (0.9f + (float)rng.NextDouble() * 0.3f)
                * (venue ? 1.4f : 1f));
            j.stars = Mathf.Clamp(def.level / 2 + 1, 1, 5);
            j.blurb = Text(j, Blurbs, rng) + " It's " + Zone(biome) + " in there: " + Need(biome)
                + (j.broken > 0 ? " The lamp gave up, a new one is by the van." : "")
                + (j.Has(Task.GravelSwap) ? " They want a new floor, too: it came with the van." : "")
                + (j.decorWanted > 0 ? " New decorations are packed." : "");
            Scapes.Dress(j);
            return j;
        }

        static string Need(Biome b) => b == Biome.Desert ? "warm and dry."
            : b == Biome.Woodland ? "mild, not too dry."
            : "warm and dripping wet. Bring the spray bottle.";

        static readonly string[] VivSetupBlurbs =
        {
            "{0} wants a piece of shore in the living room: \"{1}\". Floor, rocks, wall, lamps, pump and tenants are in the van. The water comes out of your hose.",
            "An empty tank, half of it for feet, half of it for fins. {0} would like \"{1}\" in there. Floor and wall first, then rocks and plants, fill the pool, and let everybody in last.",
        };

        /// <summary>A vivarium in the first tank (one of the finished ones in Scapes): to clean, pool and all, or to set up from bare
        /// glass.</summary>
        public static JobOffer MakeViv(int loc, System.Random rng, int level, bool setup = false)
        {
            var def = Locations.Def(loc);
            var j = new JobOffer { loc = loc, seed = rng.Next(1, 1000000), client = def.client, water = Water.Land, tasks = Scapes.VivBit };
            int k = Scapes.For(j);
            if (k < 0) return Make(loc, rng, level);
            var s = Scapes.All[k];
            // (one tank only in the first three homes)
            void Add(params Task[] l)
            {
                foreach (var x in l) j.tasks |= 1 << (int)x;
            }
            float area = Area(loc, true), first = s.size.x * s.size.z;
            bool venue = Locations.IsVenue(loc);
            int others = loc <= 3 ? 0 : Mathf.Clamp(Mathf.RoundToInt((area - first) * (venue ? 0.5f : 1f)), 0, 6);
            j.fish = s.fish.Length + others;
            j.stars = Mathf.Clamp(def.level / 2 + 1, 1, 5);
            if (setup)
            {
                Add(Task.Pour, Task.Rearrange, Task.Install, Task.Refill, Task.Stock, Task.GlassOut, Task.Climate);
                j.dirt = 70;
                j.decorWanted = Mathf.Min(s.parts.Length, s.set.Length + 2);
                j.title = "New Shore: " + s.name;
                j.blurb = string.Format(VivSetupBlurbs[rng.Next(VivSetupBlurbs.Length)], def.client, s.name);
                j.pay = Mathf.RoundToInt(
                    (210 + def.level * 88 + 7 * 28 + area * 60 + s.fish.Length * 4) * (0.9f + (float)rng.NextDouble() * 0.25f));
                return j;
            }
            j.dirt = Mathf.Clamp(100 + def.level * 10 + rng.Next(-20, 35), 60, 210);
            Add(Task.GlassIn, Task.GlassOut, Task.Catch, Task.Drain, Task.Refill, Task.Return, Task.Climate, Task.Decor, Task.Gravel,
                Task.Junk, Task.Equip);
            j.tasks |= Scapes.JobBit;
            j.junk = 2 + rng.Next(0, 3);
            j.broken = 1 + (rng.NextDouble() < 0.3 + def.level * 0.04 ? 1 : 0);
            int nt = 11;
            j.pay = Mathf.RoundToInt((120 + def.level * 66 + nt * 20 + area * 46 + s.fish.Length * 3)
                * (0.95f + (float)rng.NextDouble() * 0.3f) * (venue ? 1.3f : 1f));
            j.title = s.title;
            j.blurb = string.Format(s.blurb, def.client)
                + (j.broken > 1 ? " The pool pump gave up, and so did a lamp: new ones are by the van."
                    : " The pool pump gave up: a new one is by the van.")
                + (s.brack ? " Careful, that pool is brackish: use the salt hose." : "");
            return j;
        }

        /// <summary>A bare terrarium to furnish from scratch.</summary>
        public static JobOffer MakeSetup(int loc, System.Random rng)
        {
            var def = Locations.Def(loc);
            var j = new JobOffer { loc = loc, seed = rng.Next(1, 1000000), client = def.client, water = Water.Land };
            var biome = BiomeOf(j);
            j.title = SetupTitles[biome == Biome.Desert ? rng.Next(2) * 2
                : biome == Biome.Rainforest ? new[] { 1, 4 }[rng.Next(2)]
                : 2 + rng.Next(2)];
            j.blurb = string.Format(SetupBlurbs[rng.Next(SetupBlurbs.Length)], def.client, Zone(biome));
            foreach (var x in new[] { Task.Pour, Task.Rearrange, Task.Install, Task.Stock, Task.GlassOut, Task.Climate })
                j.tasks |= 1 << (int)x;
            j.dirt = 70;
            j.decorWanted = 3 + rng.Next(0, 3);
            float area = Area(loc);
            j.fish = Mathf.Clamp(Mathf.RoundToInt(area * (Locations.IsVenue(loc) ? 0.5f : 1.1f) + rng.Next(1, 3)), 1,
                Locations.IsVenue(loc) ? 10
                    : 6);
            j.pay = Mathf.RoundToInt((140 + def.level * 82 + 6 * 26 + area * 58) * (0.9f + (float)rng.NextDouble() * 0.25f));
            j.stars = Mathf.Clamp(def.level / 2 + 1, 1, 5);
            return j;
        }

        public static string Name(Task t, JobOffer j)
        {
            if (j.Viv)
            {
                int k = Scapes.For(j);
                bool br = k >= 0 && Scapes.All[k].brack;
                switch (t)
            {
                case Task.Catch: return "Catch everybody (glove + net)";
                case Task.Drain: return "Drain the pool";
                case Task.Refill: return br ? "Fill the pool: brackish (SALT hose)" : "Fill the pool with freshwater";
                case Task.Return: return "Bring everybody back home";
                case Task.Equip: return "Replace the broken pump or lamp";
                case Task.Install: return "Put up the wall, pump and lamps";
                case Task.Stock: return "Let everybody move in, fish and all";
            }
            }
            switch (t)
            {
                case Task.Catch: return "Catch the animals (glove > carrier)";
                case Task.GlassIn: return "Brush the glass inside";
                case Task.Gravel: return "Sift the floor clean (vacuum)";
                case Task.Decor: return "Scrub decor & plants";
                case Task.Equip: return j.Ill == Ailment.Bone ? "Replace the dead UV light" : "Replace the broken lamp or gear";
                case Task.WaterChange: return "Change the pool's water until it is clear";
                case Task.Return: return "Let the animals back in";
                case Task.Junk: return "Pick up what they left behind";
                case Task.GravelSwap: return "New floor (sweep out, pour in)";
                case Task.Climate: return "Get the climate right";
                case Task.Pour: return "Pour in the new floor";
                case Task.Rearrange: return j.Setup ? "Decorate (" + j.decorWanted + " pieces)" : null;
                case Task.Install: return "Put up the wall, install the lamps";
                case Task.Stock: return "Let the animals move in";
                case Task.GlassOut: return j.Setup ? "Wipe off the fingerprints" : null;
            }
            return null;
        }

        public static string Short(Task t)
        {
            switch (t)
            {
                case Task.Drain: return "Drain pool";
                case Task.Refill: return "Fill pool";
                case Task.Catch: return "Catch animals";
                case Task.Return: return "Return animals";
                case Task.Gravel: return "Floor";
                case Task.GravelSwap: return "New floor";
                case Task.Pour: return "Pour floor";
                case Task.Junk: return "Droppings";
                case Task.Stock: return "Move in";
                case Task.Equip: return "Lamps";
                case Task.Install: return "Install lamps";
            }
            return null;
        }

        static readonly Dictionary<int, string[]> Lines = new Dictionary<int, string[]>
        {
            { 1, new[] { "He's a hundred and four, dear. He likes the radio.", "He ate my slippers. Both of them.",
                "Mind his shell, I just polished it." } },
            { 2, new[] { "If anyone asks, that's a houseplant.", "He pays no rent, but he eats the spiders.",
                "Dude, he licked his own eye. Did you see that?" } },
            { 3, new[] { "It has never needed a filling. Remarkable.", "Patients love it. From over there.",
                "Please close the lid. PLEASE close the lid." } },
            { 4, new[] { "Kids! That is NOT a hat!", "Was that its tail? Is it supposed to do that?",
                "Last week it sat in the bread bin." } },
            { 6, new[] { "They dine better than most of my guests.", "Jenkins, stop hiding behind the curtain.",
                "It matches the curtains. That's why I bought it." } },
            { 7, new[] { "Do not lick the specimens. I will not say it again.", "That one has learned to open doors. Hm.",
                "It sheds every Tuesday. We don't know why." } },
            { 17, new[] { "That one's a stick. No. No, it isn't.", "He's not dead, he's basking. He's been basking since May.",
                "Count them when you're done. There should be as many as before. Roughly.",
                "The cart is for the gear. Not for racing. I saw you." } },
        };
        public static string Line(JobOffer j, System.Random r) => Text(j, Lines, r);
    }

    public partial class World
    {
        static int TerraFloorPick(System.Random rng, Biome b, int level, int not)
        {
            var pool = new List<int>();
            foreach (int f in TerraSets.Floors[(int)b]) if (f != not && FloorArt.Get(f).level <= level + 2 && !pool.Contains(f))
                pool.Add(f);
            if (pool.Count == 0) foreach (int f in TerraSets.Floors[(int)b])
                if (f != not) pool.Add(f);
            return pool[rng.Next(pool.Count)];
        }

        static int TerraWallPick(System.Random rng, Biome b, int level)
        {
            var pool = new List<int>();
            foreach (int w in TerraSets.Walls[(int)b]) if (BackArt.Get(w).level <= level + 2) pool.Add(w);
            if (pool.Count == 0) pool.AddRange(TerraSets.Walls[(int)b]);
            return pool[rng.Next(pool.Count)];
        }

        static int TerraTier(int level) => Mathf.Clamp(1 + level / 4, 1, 3);

        static List<EquipType> TerraGear(System.Random rng, Biome b, bool all)
        {
            var l = new List<EquipType> { EquipType.Heater, EquipType.Light };
            if (b == Biome.Rainforest && (all || rng.NextDouble() < 0.45)) l.Add(EquipType.Filter);
            return l;
        }

        /// <summary>Which animals live in this tank: one kind (two in a big one), none longer than half of it.</summary>
        List<FishSpecies> TerraFolk(System.Random rng, Biome b, Vector3 size, int n, int maxR)
        {
            if (Meta.I.job != null && Meta.I.job.loc == 1 && FishDB.ByName("Red-footed Tortoise") is FishSpecies old)
                return new List<FishSpecies> { old }; // (Edna's has outlived three husbands)
            if (Ailments.Get(JobIll).who == Patient.Reptile && VetFolk(rng, b, size, maxR, JobIll) is List<FishSpecies> ill) return ill;
            if (n == 1 && maxR >= 1 && Oddball(rng, b, false, size, 0.15f, null) is FishSpecies odd) return new List<FishSpecies> { odd };
            var l = TerraSets.Pick(rng, b, size.x > 1.5f && n > 2 ? 2 : 1, 0, Mathf.Max(1, maxR), Mathf.Max(0.16f, size.x * 0.55f));
            if (l.Count == 0) l = TerraSets.Pick(rng, b, 1, 0, 4, 0.4f);
            if (l.Count > 1
                && !(Mathf.Max(l[0].critter.tMin, l[1].critter.tMin) <= Mathf.Min(l[0].critter.tMax, l[1].critter.tMax)
                    && Mathf.Max(l[0].critter.hMin, l[1].critter.hMin) <= Mathf.Min(l[0].critter.hMax, l[1].critter.hMax)))
                l.RemoveAt(1); // (a salamander and a python can't agree on the thermostat)
            return l;
        }

        static bool SameClimate(Critter a, Critter b) =>
            Mathf.Max(a.tMin, b.tMin) <= Mathf.Min(a.tMax, b.tMax) && Mathf.Max(a.hMin, b.hMin) <= Mathf.Min(a.hMax, b.hMax);

        /// <summary>Now and then somebody lives there who is in no book: a goofy land animal that fits the tank, the climate and
        /// whoever lives there already (null = not this time).</summary>
        internal static FishSpecies Oddball(System.Random rng, Biome b, bool pool, Vector3 size, float chance, List<FishSpecies> with)
        {
            if (rng.NextDouble() >= chance) return null;
            var can = new List<FishSpecies>();
            foreach (var s in FishDB.All)
            {
                if (s.critter == null || s.bred || s.cat == FishCat.Normal || s.critter.biome != b || s.critter.pool != Water.None != pool) continue;
                if (s.length > Mathf.Max(0.16f, size.x * 0.55f)) continue;
                if (with != null)
                {
                    var all = new List<FishSpecies>(with) { s };
                    if (Community.Check(all, out _, out _) != Community.Clash.None) continue;
                    if (with.Exists(o => o.critter is Critter c && !SameClimate(c, s.critter))) continue;
                }
                can.Add(s);
            }
            return can.Count == 0 ? null : can[rng.Next(can.Count)];
        }

        /// <summary>Where the pieces of a terrarium go: the big one to one side, the bowl in front, plants along the wall.</summary>
        static Vector3 TerraSpot(System.Random rng, TankView v, int k, int n)
        {
            var s = v.spec.size;
            float R() => (float)rng.NextDouble() - 0.5f;
            if (k == 0) return new Vector3(-s.x * 0.22f + R() * 0.08f * s.x, 0, -s.z * 0.06f);
            if (k == 1) return new Vector3(s.x * (0.3f + R() * 0.08f), 0, s.z * 0.22f);
            float u = n <= 3 ? 0.55f : (k - 2f) / Mathf.Max(1f, n - 3f);
            return new Vector3(Mathf.Lerp(-0.42f, 0.43f, u) * s.x + R() * 0.05f * s.x, 0,
                (k % 2 == 0 ? -0.28f : -0.1f + 0.2f * (k % 3 - 1)) * s.z);
        }

        public void TestPut(PropRt p, Vector3 at)
        {
            E(Op.PropPlace).I(p.id).V(at).Q(Quaternion.identity).I(-1).I(-1);
            Commit();
        }

        public static Vector3 TestTerraSpot(System.Random rng, TankView v, int k, int n) => TerraSpot(rng, v, k, n);

        /// <summary>Server: piece k of n in a terrarium: something big, a bowl, plants (null = there is no such piece).</summary>
        PropRt TerraPiece(TankRt t, Biome biome, int k, int n, byte dirt, System.Random rng)
        {
            var pm = k == 0 ? TerraSets.BigOne(biome, rng)
                : k == 1 ? TerraSets.Bowl(biome, rng)
                : k % 5 == 4 && t.v.spec.size.x > 1.5f ? TerraSets.BigOne(biome, rng)
                : TerraSets.SmallOne(biome, rng);
            var d = ItemDB.ByModel(pm);
            if (d == null) return null;
            var lp = TerraSpot(rng, t.v, k, n);
            lp.y = t.v.baseY - 0.01f;
            lp = InFront(t.v, d, lp);
            return S_SpawnProp(d.id, t.v.LocalToWorld(lp),
                t.v.transform.rotation * Quaternion.Euler(0, k == 0 ? rng.Next(-25, 26) : rng.Next(360), 0), false, t.id, -1, rng.Next(),
                dirt);
        }

        void PopulateTerra(JobOffer j)
        {
            var rng = new System.Random(j.seed);
            var def = Locations.Def(j.loc);
            var ask = TerraJobs.BiomeOf(j);
            int maxR = Mathf.Clamp(def.level / 2, 0, 3), left = j.fish, broken = j.broken, junk = j.junk;
            var places = info.SlotsFor(j);
            int slots = places.Count;
            int si = Scapes.For(j);
            var scape = si < 0 ? null : Scapes.All[si];
            for (int ti = 0; ti < slots; ti++)
            {
                var slot = places[ti];
                var spec = slot.spec;
                spec.water = Water.Land;
                // (the zoo's Terrarium House has a climate for every window; the vet always comes for one kind of animal)
                var biome = slot.biome >= 0 && j.Ill == Ailment.None ? (Biome)slot.biome : ask;
                spec.background = TerraWallPick(rng, biome, def.level);
                spec.substrate = (spec.substrate & ~127) | TerraFloorPick(rng, biome, def.level, -1);
                var sc = ti == 0 ? scape : null;
                var at = slot.pos;
                if (sc != null) { spec = sc.Spec(spec); at = Scapes.Back(sc, slot.pos, slot.yaw, slot.spec.size); }
                bool viv = sc != null && sc.viv > 0;
                var t = S_SpawnTank(spec, at, slot.yaw, viv ? 0.95f
                    : 0f, viv ? 0.45f + j.dirt / 255f * 0.35f : 0f, Water.Land, rng.Next(1, 99999), (byte)j.dirt, false);
                if (viv) jobPool[t.id] = sc.brack ? Water.Brackish : Water.Fresh;
                // lamps, and in a rainforest maybe rain
                bool damp = j.Ill != Ailment.None && !j.Has(Task.Climate); // (the vet was called about something else: the air is fine)
                var gear = TerraGear(rng, biome, damp);
                bool lampOut = false;
                if (viv) gear.Insert(0, EquipType.AirPump);
                foreach (var et in gear)
                {
                    var ed = ItemDB.LandEquip(et, TerraTier(def.level));
                    if (ed == null) continue;
                    bool bad = j.Ill == Ailment.Bone ? et == EquipType.Light
                        : broken > 0 && (et == EquipType.AirPump || et == EquipType.Heater || rng.NextDouble() < 0.35);
                    if (bad)
                    {
                        broken--;
                        if (et == EquipType.Heater) lampOut = true;
                    }
                    var p = S_SpawnProp(ed.id, Vector3.zero, Quaternion.identity, bad, t.id, (int)et, rng.Next(), (byte)(j.dirt * 0.8f));
                    jobSlotOrig[t.id * 8 + (int)et] = ed.id;
                    jobEquipIds.Add(p.id);
                    if (bad)
                    {
                        jobSlotsNeeded[t.id * 8 + (int)et] = 1;
                        S_SpawnProp(ItemDB.Package, LoadSpot(loadNext++), LoadRot, false, -1, -1, 0, 0, ed.id, 1);
                    }
                }
                int nd = Mathf.Clamp(Mathf.RoundToInt(spec.size.x * 3.2f + 2 + rng.Next(0, 2)), 3, 14);
                if (sc != null) { nd = 0; S_Scape(t, sc, (byte)Mathf.Clamp(j.dirt + 20, 0, 255), rng); }
                for (int k = 0; k < nd; k++)
                {
                    var dp = TerraPiece(t, biome, k, nd, (byte)Mathf.Clamp(j.dirt + 20, 0, 255), rng);
                    if (dp != null) jobDecorOrig[dp.id] = dp.def.id;
                }
                if (viv)
                {
                    var tenants = new List<FishSpecies>();
                    foreach (var who in sc.fish) if (FishDB.ByName(who) is FishSpecies w) tenants.Add(w);
                    if (JobIll == Ailment.None
                        && Oddball(new System.Random(j.seed * 7 + t.id), biome, true, spec.size, 0.15f, tenants) is FishSpecies guest)
                        tenants.Add(guest);
                    foreach (var w in tenants)
                    {
                        var f = S_SpawnFish(w.id, FC.Tank, t.id,
                            DropSpot(t, w,
                                new Vector3(((float)rng.NextDouble() - 0.5f) * spec.size.x * 0.8f, 0,
                                    ((float)rng.NextDouble() - 0.5f) * spec.size.z * 0.7f)), 0, false, true);
                        jobFish.Add(f.a.uid);
                        jobHome[f.a.uid] = t.id;
                    }
                    left = Mathf.Max(0, left - sc.fish.Length);
                }
                int nf = viv ? 0
                    : ti == slots - 1 ? left
                    : Mathf.Min(left, Mathf.Max(1, Mathf.RoundToInt(left * spec.size.x / TotalWidth(j))));
                left -= nf;
                var folk = nf == 0 ? null : TerraFolk(rng, biome, spec.size, nf, maxR);
                for (int k = 0; k < nf; k++)
                {
                    var f = S_SpawnFish(folk[k % folk.Count].id, FC.Tank, t.id,
                        DropSpot(t, folk[k % folk.Count],
                            new Vector3(((float)rng.NextDouble() - 0.5f) * spec.size.x * 0.8f, 0,
                                (float)rng.NextDouble() * spec.size.z * 0.4f)), 0, false, true);
                    jobFish.Add(f.a.uid);
                    jobHome[f.a.uid] = t.id;
                }
                int nj = ti == slots - 1 ? junk : Mathf.Min(junk, Mathf.CeilToInt(j.junk / (float)slots));
                junk -= nj;
                for (int k = 0; k < nj; k++) jobJunk.Add(SpawnMess(t, rng).id);
                // (somebody mistook the pool for a bin)
                if (viv)
                {
                    var at2 = t.v.PoolDeep;
                    at2.x += ((float)rng.NextDouble() - 0.5f) * 0.12f;
                    at2.y = t.v.BedY(at2.x, at2.z) + 0.01f;
                    int jk = new[] { ItemDB.Boot, ItemDB.Can, ItemDB.Sock }[rng.Next(3)];
                    at2 = InFront(t.v, ItemDB.Get(jk), at2);
                    jobJunk.Add(S_SpawnProp(jk, t.v.LocalToWorld(at2), t.v.transform.rotation * Quaternion.Euler(0, rng.Next(360), 0),
                        false, t.id, -1).id);
                }
                // cold if the lamp is out, dried out if nobody sprayed
                ClimateWant(t, out float wt, out float wh, out _, out _, out _, out _);
                t.temp = lampOut ? RoomTemp : wt;
                // (and now and then somebody has been playing with the thermostat, but not when the vet is called: one thing at a time)
                if (!lampOut && j.Ill == Ailment.None && rng.Next(3) == 0)
                    t.temp = Mathf.Clamp(wt + (rng.Next(2) == 0 ? -6f : 6f), DialMin, DialMax);
                t.dial = Mathf.Clamp(t.temp, DialMin, DialMax);
                t.hum = damp ? wh : biome == Biome.Desert ? Mathf.Min(wh, RoomHum) : Mathf.Min(wh - 14f, RoomHum + 6f);
                S_Climate(t);
            }
            if (j.Viv)
            {
                S_SpawnProp(ItemDB.Bucket, BucketSpot(), Quaternion.identity);
                S_SpawnProp(ItemDB.Carrier, CarrierSpotByVan(), Quaternion.Euler(0, vanYaw + 90f, 0));
            }
            else S_SpawnProp(ItemDB.Carrier, BucketSpot(), Quaternion.identity);
            if (j.Has(Task.GravelSwap)) foreach (var t in tanks.Values)
            {
                int now = t.v.spec.substrate & 63;
                jobGravelOrig[t.id] = now;
                S_SpawnProp(ItemDB.FloorItem(TerraFloorPick(rng, TerraSets.OfFloor(now), def.level, now)), LoadSpot(loadNext++), LoadRot);
            }
            for (int k = 0; k < j.decorWanted; k++)
                S_SpawnProp(ItemDB.Package, LoadSpot(loadNext++), LoadRot, false, -1, -1, 0, 0,
                    ItemDB.ByModel(TerraSets.SmallOne(ask, rng)).id, 1);
            JobPeople(j);
        }

        void PopulateTerraSetup(JobOffer j)
        {
            var rng = new System.Random(j.seed);
            var def = Locations.Def(j.loc);
            var biome = TerraJobs.BiomeOf(j);
            int maxR = Mathf.Clamp(def.level / 2, 0, 3), left = j.fish;
            var places = info.SlotsFor(j);
            int slots = places.Count;
            Vector3 Next() => LoadSpot(loadNext++);
            int si = Scapes.For(j);
            var plan = si < 0 ? null : Scapes.All[si];
            for (int ti = 0; ti < slots; ti++)
            {
                var sc = ti == 0 ? plan : null;
                var slot = places[ti];
                var spec = slot.spec;
                spec.water = Water.Land;
                spec.background = 0;
                int sub = TerraFloorPick(rng, biome, def.level, -1), wall = TerraWallPick(rng, biome, def.level);
                var at = slot.pos;
                if (sc != null)
                {
                    sub = sc.floor;
                    wall = sc.back;
                    spec = sc.Spec(spec);
                    spec.background = 0;
                    at = Scapes.Back(sc, slot.pos, slot.yaw, slot.spec.size);
                }
                spec.substrate = (spec.substrate & ~127) | sub | 64;
                var t = S_SpawnTank(spec, at, slot.yaw, 0f, 0f, Water.Land, rng.Next(1, 99999), (byte)j.dirt, false);
                t.temp = RoomTemp;
                t.hum = RoomHum;
                S_Climate(t);
                if (sc != null) jobPool[t.id] = sc.brack ? Water.Brackish : Water.Fresh;
                S_SpawnProp(ItemDB.FloorItem(sub), Next(), LoadRot);
                jobBack[t.id] = wall;
                S_SpawnProp(ItemDB.BackItem(wall), Next(), LoadRot);
                var gear = TerraGear(rng, biome, true);
                if (sc != null) gear.Insert(0, EquipType.AirPump);
                foreach (var et in gear)
                {
                    var ed = ItemDB.LandEquip(et, TerraTier(def.level));
                    if (ed == null) continue;
                    jobSlotsNeeded[t.id * 8 + (int)et] = 1;
                    S_SpawnProp(ItemDB.Package, Next(), LoadRot, false, -1, -1, 0, 0, ed.id, 1);
                }
                if (sc != null)
                {
                    // one box or bag for each kind
                    var kinds = new List<string>();
                    foreach (var who in sc.fish) if (!kinds.Contains(who)) kinds.Add(who);
                    foreach (var who in kinds)
                    {
                        var w = FishDB.ByName(who);
                        if (w == null) continue;
                        int c = 0;
                        foreach (var x in sc.fish) if (x == who) c++;
                        S_SpawnProp(w.critter != null ? ItemDB.CritterBox : ItemDB.FishBag, Next(), LoadRot, false, -1, -1, 0, 0, w.id, c);
                        jobStockTotal += c;
                    }
                    left = Mathf.Max(0, left - sc.fish.Length);
                    continue;
                }
                int nf = ti == slots - 1 ? left : Mathf.Min(left, Mathf.Max(1, Mathf.RoundToInt(left * spec.size.x / TotalWidth(j))));
                left -= nf;
                if (nf <= 0) continue;
                var folk = TerraFolk(rng, biome, spec.size, nf, maxR);
                for (int k = 0; k < folk.Count; k++)
                {
                    int c = k == folk.Count - 1 ? nf : Mathf.Max(1, nf / 2);
                    nf -= c;
                    if (c <= 0) continue;
                    S_SpawnProp(ItemDB.CritterBox, Next(), LoadRot, false, -1, -1, 0, 0, folk[k].id, c);
                    jobStockTotal += c;
                }
            }
            // (the pieces that make it what it is come first, then what grows between them)
            var order = new List<PM>();
            if (plan != null)
            {
                order.AddRange(plan.set);
                foreach (var p in plan.parts) if (System.Array.IndexOf(plan.set, p.m) < 0 && !order.Contains(p.m)) order.Add(p.m);
                while (order.Count < j.decorWanted) order.Add(PM.S_PebbleShore);
            }
            for (int k = 0; k < j.decorWanted; k++)
                if (plan != null) S_SpawnProp(ItemDB.Package, Next(), LoadRot, false, -1, -1, 0, 0, ItemDB.ByModel(order[k]).id, 1);
                else S_SpawnProp(ItemDB.Package, Next(), LoadRot, false, -1, -1, 0, 0,
                    ItemDB.ByModel(k == 0 ? TerraSets.BigOne(biome, rng) : k == 1 ? TerraSets.Bowl(biome, rng) : TerraSets.SmallOne(biome,
                        rng)).id, 1);
            JobPeople(j);
        }

        /// <summary>The client, and visitors if the place has any.</summary>
        void JobPeople(JobOffer j)
        {
            customerNpc = nextNpcId++;
            Physics.SyncTransforms();
            NavGrid.Invalidate();
            var at = CustomerSpot(info.customerPos);
            E(Op.NpcSpawn).I(customerNpc).I(0).V(at).F(info.customerYaw).I(info.customerLook).Str(j.client);
            E(Op.NpcGoal).I(customerNpc).V(at).B(0);
            Commit();
            customerStateT = 6f;
            customerWatching = false;
            SpawnVisitors();
        }
    }
}

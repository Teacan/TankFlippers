using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Colour variants a fish can be born with.</summary>
    public enum Morph : byte { None, Albino, Golden, Neon, Galaxy }

    /// <summary>
    /// Colour variants. A variant is a species of its own to the rest of the game: its id is the id of the plain fish plus
    /// <see cref="Step"/> times the variant, so nets, bags, tanks, saves and prices need to know nothing about it
    /// (<see cref="FishDB.Get"/> makes it on first use; the paint: MorphArt).
    /// </summary>
    public static class Morphs
    {
        public const int Step = 1000, Kinds = 4;
        public static readonly string[] Names = { "", "Albino", "Golden", "Neon", "Galaxy" };
        public static readonly string[] Cols = { "ffffff", "ff9a9a", "ffb81f", "17d8f0", "9a5cff" };
        static readonly float[] mul = { 1f, 1.8f, 2.5f, 3.2f, 5f };
        static readonly int[] bonus = { 0, 25, 45, 70, 150 };
        static readonly string[] desc =
        {
            "", "Born without a drop of colour. Red eyes, sunscreen advised.", "Shines like the inside of a pharaoh's bathroom.",
            "Glows in the dark, and in the light, and through curtains.", "Wears a small part of the universe. Nobody knows which part is missing."
        };

        public static int Id(FishSpecies s, Morph m) => s.Root.id + (int)m * Step;

        /// <summary>What a variant is worth: a multiple of the plain fish and something on top; the dear ones gain less.</summary>
        public static int Price(FishSpecies s, Morph m)
        {
            float share = s.rarity == Rarity.Legendary ? 0.3f : s.rarity == Rarity.Epic ? 0.5f : 1f;
            return Mathf.RoundToInt(s.price * (1f + (mul[(int)m] - 1f) * share)) + bonus[(int)m];
        }

        internal static FishSpecies Make(FishSpecies s, Morph m)
        {
            var v = s.Copy();
            v.id = Id(s, m);
            v.morph = m;
            v.root = s;
            v.name = Named(s.name, m);
            v.price = Price(s, m);
            v.rarity = (Rarity)Mathf.Min((int)Rarity.Legendary, (int)s.rarity + (m == Morph.Galaxy ? 2 : 1));
            v.desc = desc[(int)m] + " " + s.desc;
            return v;
        }

        /// <summary>"A Rock" becomes "Golden Rock", and a Goldfish that is golden all over deserves a better word.</summary>
        static string Named(string name, Morph m)
        {
            if (name.StartsWith("A ")) name = name.Substring(2);
            else if (name.StartsWith("The ")) name = name.Substring(4);
            string first = m == Morph.Golden && name.StartsWith("Gold") ? "Solid Gold" : m == Morph.Neon && name.StartsWith("Neon") ? "Extra Neon" : Names[(int)m];
            if (first == "Solid Gold" && name.StartsWith("Golden ")) name = name.Substring(7);
            else if (first == "Extra Neon") name = name.Substring(5);
            return first + " " + name;
        }

        /// <summary>The FishMart's special of the day: one fish in a rare colour (null: none today).</summary>
        public static FishSpecies Special(int day, int level)
        {
            var rng = new System.Random(day * 7717 + 31);
            if (day < 3 || rng.NextDouble() < 0.35) return null;
            var all = FishDB.All.FindAll(s => s.critter == null && !s.bred && s.cat == FishCat.Normal
                && (int)s.rarity <= (level >= 8 ? 2 : level >= 4 ? 1 : 0));
            if (all.Count == 0) return null;
            var pick = all[rng.Next(all.Count)];
            double r = rng.NextDouble();
            return FishDB.Get(Id(pick, r < 0.55 ? Morph.Albino : r < 0.85 ? Morph.Golden : r < 0.97 ? Morph.Neon : Morph.Galaxy));
        }

        public static int SpecialPrice(FishSpecies s) => Mathf.RoundToInt(s.price * 1.7f / 5f) * 5;
    }

    /// <summary>Two species that make a third one.</summary>
    public class Hybrid
    {
        public string a, b, kid;
        FishSpecies fa, fb, fk;
        public FishSpecies A => fa ??= FishDB.ByName(a);
        public FishSpecies B => fb ??= FishDB.ByName(b);
        public FishSpecies Kid => fk ??= FishDB.ByName(kid);
        public bool Of(FishSpecies x, FishSpecies y) => A == x && B == y || A == y && B == x;
    }

    /// <summary>
    /// Fish families. Two healthy grown-up fish of one kind (or the parents of a <see cref="Hybrid"/>) in a clean tank of the shop
    /// with a plant lay eggs overnight; a day later they hatch, and the young are grown up after two or three days. Everything
    /// happens in <see cref="World.BreedNight"/>; <see cref="Look"/> says what a tank is up to, the same on every PC.
    /// </summary>
    public static class Breeding
    {
        public static readonly Hybrid[] Hybrids =
        {
            new Hybrid { a = "A Rock", b = "Bristlenose Pleco", kid = "Rock Star" },
            new Hybrid { a = "Neon Tetra", b = "Swordtail", kid = "Laser Swordtail" },
            new Hybrid { a = "Yellow Tang", b = "Blue Tang", kid = "Traffic Tang" },
            new Hybrid { a = "Toastfin", b = "Breadfish", kid = "Club Sandwich" },
            new Hybrid { a = "Clownfish", b = "Pufferfish", kid = "Clownpuffer" },
            new Hybrid { a = "Betta", b = "Angelfish", kid = "Fallen Angel" },
            new Hybrid { a = "Seahorse", b = "Unicorn Tang", kid = "Sea Unicorn" },
            new Hybrid { a = "Halo Tetra", b = "Void Tetra", kid = "Twilight Tetra" },
        };

        /// <summary>The price mark of a tank whose fish are not for sale.</summary>
        public const byte Keep = 255;
        /// <summary>Of a hundred nights, how many end with eggs when everything is just right; by rarity.</summary>
        static readonly float[] luck = { 0.8f, 0.65f, 0.45f, 0.26f, 0.14f };
        internal static float Luck(FishSpecies kid) => luck[(int)kid.rarity];

        /// <summary>The hybrids. (They come after everything else in the FishDB: saves store species by position.)</summary>
        internal static void AddAll()
        {
            const Water Fr = Water.Fresh, Sa = Water.Salt;
            Kid("Rock Star", "Lapis electricus", Fr, Rarity.Rare, FishCat.Absurd,
                "Lies around all day, wears sunglasses indoors, trashes the odd castle. Still only knows one chord.")
                .Shape(Body.Rock, 0.12f, 0.4f, 0.5f).Col("#6A6472", "#E8E4F0", "#FF3A8A", "#8A8494").P(Pattern.Spots, 0.9f).F(Feat.Sunglasses)
                .B(Behave.Still, 0.2f).Pr(170);
            Kid("Laser Swordtail", "Xiphophorus luxor", Fr, Rarity.Rare, FishCat.Goofy,
                "The sword finally switched on. It hums when it turns. Please do not make the noise yourself.")
                .Shape(Body.Fish, 0.1f, 0.3f, 0.17f).T(Tail.Sword, 2.2f).D(Dorsal.Tall, 1.1f).Col("#20264A", "#FF2A5A", "#20264A", "#46508A", "#2AE8FF")
                .P(Pattern.NeonLine, 1.2f).B(Behave.Normal, 1.4f).Pr(190);
            Kid("Traffic Tang", "Zebrasoma ampelus", Sa, Rarity.Rare, FishCat.Goofy,
                "Yellow and blue make green, and then somebody added the rest of the traffic light. Swims at green only.")
                .Shape(Body.Disc, 0.16f, 0.66f, 0.15f, 0.5f, 0.35f).T(Tail.Crescent, 1.1f).D(Dorsal.Long, 1.1f)
                .Col("#2FB85A", "#FFD21F", "#1E3A6A", "#8CE09A", "#1F7A44").P(Pattern.Traffic).B(Behave.Normal, 1.2f).Pr(280);
            Kid("Club Sandwich", "Panis triplex", Fr, Rarity.Rare, FishCat.Absurd,
                "Bread, lettuce, tomato, cheese, bread. Held together by a cocktail stick and a strong family bond.")
                .Shape(Body.Bread, 0.14f, 0.55f, 0.4f).T(Tail.Fan, 0.9f).D(Dorsal.None).Col("#E8B878", "#5AB83A", "#E8402A", "#F4D8A8", "#7AC84A")
                .P(Pattern.Sandwich).B(Behave.Lazy, 0.7f).Pr(320);
            Kid("Clownpuffer", "Amphitetraodon jocosus", Sa, Rarity.Epic, FishCat.Goofy,
                "Inflates at its own jokes. Twenty of them fit into one very small castle.")
                .Shape(Body.Round, 0.13f, 0.62f, 0.52f, 0.5f, 0.7f).T(Tail.Round, 0.8f).D(Dorsal.Small, 0.8f)
                .Col("#FF7A1F", "#FFFFFF", "#141414", "#FFD0A0", "#FF9A3F").P(Pattern.ClownBands).F(Feat.PartyHat | Feat.Bowtie).E(1.45f)
                .B(Behave.Puffer, 0.9f).Pr(560);
            Kid("Fallen Angel", "Pterophyllum luciferi", Fr, Rarity.Epic, FishCat.Goofy,
                "Too much betta for heaven, too much angel for the bar. The halo is on loan.")
                .Shape(Body.Disc, 0.15f, 0.85f, 0.14f, 0.52f, 0.4f).T(Tail.Veil, 1.7f).D(Dorsal.Sail, 1.5f, 1.7f)
                .Col("#2A1838", "#C81E4A", "#E8A0FF", "#5A3A78", "#B01848").P(Pattern.Gradient, 1.2f).F(Feat.Halo).B(Behave.Lazy, 0.8f).Pr(680);
            Kid("Sea Unicorn", "Hippocampus monoceros", Sa, Rarity.Epic, FishCat.Goofy,
                "Everybody at school said they don't exist. This one goes back there on Saturdays to laugh.")
                .Shape(Body.Seahorse, 0.17f, 0.5f, 0.2f).Col("#FFE4F4", "#8AE0FF", "#FF8AD0", "#FFFFFF", "#C89AFF").P(Pattern.Rainbow, 0.7f)
                .F(Feat.Horn).B(Behave.Lazy, 0.5f).Pr(1700);
            Kid("Twilight Tetra", "Hyphessobrycon crepusculi", Fr, Rarity.Legendary, FishCat.Absurd,
                "One half of it is good, one half is the endless nothing between the stars. They take turns steering.")
                .Shape(Body.Fish, 0.08f, 0.4f, 0.17f).T(Tail.Lyre, 1.4f).D(Dorsal.Streamer, 1.2f, 1.2f).Col("#FFF8E0", "#0A0818", "#FFD86A", "#FFFFFF", "#8A7AFF")
                .P(Pattern.Gradient, 3f).F(Feat.Halo).B(Behave.Teleport, 1.2f).Pr(7800);
        }

        static FishSpecies Kid(string name, string latin, Water w, Rarity r, FishCat cat, string desc)
        {
            var s = FishDB.N(name, latin, w, r, cat, desc);
            s.bred = true;
            return s;
        }

        // ------------------------------------------------------------------ rules
        /// <summary>How many fish a tank has room for before nobody wants children any more.</summary>
        public static int Cap(TankRt t) => t.Pen ? SeaPen.Cap : Mathf.Clamp(Mathf.RoundToInt(ItemDB.Litres(t.v.spec) / 11f), 5, 26);

        /// <summary>Days until a young fish counts as grown up.</summary>
        public static byte GrowDays(FishSpecies s) => (byte)(s.Root.rarity >= Rarity.Rare ? 3 : 2);

        /// <summary>How big a fish is that has so many days to go.</summary>
        public static float Size(byte young) => young == 0 ? 1f : young == 1 ? 0.72f : young == 2 ? 0.5f : 0.36f;

        /// <summary>One night of family planning: who, how likely, or what is missing.</summary>
        public struct Look
        {
            /// <summary>A couple lives here.</summary>
            public bool pair;
            public FishRt a, b;
            /// <summary>What they would have.</summary>
            public FishSpecies kid;
            public float chance;
            /// <summary>What keeps them from it ("a plant"), empty when all is well.</summary>
            public string need;
        }

        static readonly List<FishRt> grown = new List<FishRt>();
        static readonly List<Look> couples = new List<Look>();

        /// <summary>The couples of a tank of your own. The first one is the likeliest.</summary>
        public static List<Look> Couples(World w, TankRt t)
        {
            if (t != null && t.Land) return Nests.Couples(w, t);
            couples.Clear();
            grown.Clear();
            if (w == null || t == null || !t.shop || t.v == null) return couples;
            int all = 0;
            foreach (var f in w.fish.Values)
            {
                if (f.c != FC.Tank || f.cid != t.id || f.a.state == FishState.Dead) continue;
                all++;
                if (f.young == 0 && f.a.sick < 0.3f && f.a.sp.critter == null) grown.Add(f);
            }
            if (grown.Count < 2) return couples;
            grown.Sort((x, y) => x.a.uid.CompareTo(y.a.uid));
            string need = Need(w, t, all, out float mood);
            for (int i = 0; i < grown.Count; i++)
                for (int k = i + 1; k < grown.Count; k++)
                {
                    FishSpecies x = grown[i].a.sp.Root, y = grown[k].a.sp.Root, kid = Match(x, y);
                    if (kid == null) continue;
                    int same = couples.FindIndex(c => c.kid == kid);
                    // (a coloured parent comes first: that is what the breeder is waiting for)
                    bool coloured = grown[i].a.sp.morph != Morph.None || grown[k].a.sp.morph != Morph.None;
                    if (same >= 0 && !coloured) continue;
                    var l = new Look { pair = true, a = grown[i], b = grown[k], kid = kid, need = need,
                        chance = need.Length > 0 ? 0f : Mathf.Clamp(luck[(int)kid.rarity] * mood, 0.01f, 0.95f) };
                    if (same < 0) couples.Add(l);
                    else if (Colours(l) > Colours(couples[same])) couples[same] = l;
                }
            couples.Sort((x, y) => y.chance != x.chance ? y.chance.CompareTo(x.chance) : x.kid.id.CompareTo(y.kid.id));
            return couples;
        }

        static int Colours(Look l) => (l.a.a.sp.morph != Morph.None ? 1 : 0) + (l.b.a.sp.morph != Morph.None ? 1 : 0)
            + (l.a.a.sp.morph != Morph.None && l.a.a.sp.morph == l.b.a.sp.morph ? 1 : 0);

        public static bool Hybrid(FishSpecies s)
        {
            foreach (var h in Hybrids) if (h.Kid == s.Root) return true;
            return false;
        }

        /// <summary>What two plain species have together: more of the same, a hybrid, or nothing (null).</summary>
        public static FishSpecies Match(FishSpecies x, FishSpecies y)
        {
            if (x == y) return x;
            foreach (var h in Hybrids) if (h.Of(x, y)) return h.Kid;
            return null;
        }

        static string Need(World w, TankRt t, int all, out float mood)
        {
            mood = 1f;
            if (t.Pen)
            {
                // (the sea has everything they could wish for, except your sandwiches)
                mood = t.fed ? 1.6f : 1.15f;
                return all >= Cap(t) ? "more room (" + all + " of " + Cap(t) + ")" : "";
            }
            int plants = 0;
            foreach (var p in w.props.Values)
                if (p.tank == t.id && p.slot < 0 && !p.broken && p.def.cat == ItemCat.Plant && Plants.Fx(p.def.model) != PlantFx.Fake) plants++;
            var heater = w.EquipIn(t, EquipType.Heater);
            float glass = (t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f;
            if (t.level < 0.6f) return "more water";
            if (t.murk > 0.3f) return "clearer water";
            if (glass < 0.55f) return "a cleaner tank";
            if (plants == 0) return "a plant to hide the eggs";
            if (all >= Cap(t)) return "more room (" + all + " of " + Cap(t) + ")";
            mood = (plants == 1 ? 0.75f : plants == 2 ? 0.88f : 1f) * Mathf.Lerp(0.7f, 1f, Mathf.InverseLerp(0.55f, 0.9f, glass))
                * (heater != null && !heater.broken ? 1f : 0.8f) * (t.fed ? 1.2f : 0.85f);
            return "";
        }

        /// <summary>How many eggs a species lays.</summary>
        public static int Litter(System.Random rng, FishSpecies s) => s.rarity == Rarity.Common ? rng.Next(3, 7)
            : s.rarity == Rarity.Uncommon ? rng.Next(2, 6)
            : s.rarity == Rarity.Rare ? rng.Next(2, 4)
            : s.rarity == Rarity.Epic ? rng.Next(1, 3)
            : 1;

        /// <summary>The colour of one child: two parents of one colour pass it on three times out of four, one alone about every third
        /// time, and every now and then nature has an idea of her own.</summary>
        public static Morph Colour(System.Random rng, Morph a, Morph b)
        {
            double r = rng.NextDouble();
            if (a == b && a != Morph.None) { if (r < 0.75) return a; }
            else if (a != Morph.None && r < 0.35) return a;
            else if (b != Morph.None && r >= 0.35 && r < 0.7) return b;
            if (rng.NextDouble() >= 0.05) return Morph.None;
            double m = rng.NextDouble();
            return m < 0.5 ? Morph.Albino : m < 0.78 ? Morph.Golden : m < 0.93 ? Morph.Neon : Morph.Galaxy;
        }
    }

    /// <summary>What the Fishdex pays for a growing collection: money, and pieces no shop sells.</summary>
    public static class DexGoals
    {
        public enum Track : byte { Species, Colours, Hybrids }

        public struct Goal
        {
            public Track track;
            public int need, money;
            public PM gift;
        }

        static Goal G(Track t, int need, int money, PM gift = PM.None) => new Goal { track = t, need = need, money = money, gift = gift };

        /// <summary>(Meta.dexPaid remembers them by position: new ones go to the end.)</summary>
        public static readonly Goal[] All =
        {
            G(Track.Species, 8, 200), G(Track.Species, 20, 600, PM.DexGuppy), G(Track.Species, 40, 1500), G(Track.Species, 70, 3000, PM.DexPearl),
            G(Track.Species, 110, 6000), G(Track.Species, 160, 12000),
            G(Track.Colours, 2, 250), G(Track.Colours, 8, 1200, PM.DexGlobe), G(Track.Colours, 20, 3500), G(Track.Colours, 45, 9000),
            G(Track.Hybrids, 1, 300), G(Track.Hybrids, 4, 1500, PM.DexHelix), G(Track.Hybrids, 8, 5000), G(Track.Hybrids, 12, 9000),
        };

        public static readonly string[] Names = { "Species", "Colours", "Hybrids" };
        public static readonly string[] Cols = { "8a4aff", "ff9a2a", "ff5a9a" };

        public static int Have(Meta m, Track t)
        {
            if (t == Track.Species) return m.DexCount(3);
            if (t == Track.Colours) return m.MorphCount();
            int n = 0;
            foreach (var h in Breeding.Hybrids) if (m.dex[h.Kid.id] >= 3) n++;
            foreach (var h in Nests.Mixed) if (m.dex[h.Kid.id] >= 3) n++;
            return n;
        }

        public static bool Paid(Meta m, int i) => (m.dexPaid & 1 << i) != 0;
        public static bool Ready(Meta m, int i) => !Paid(m, i) && Have(m, All[i].track) >= All[i].need;

        /// <summary>How many rewards wait to be picked up.</summary>
        public static int Waiting(Meta m)
        {
            int n = 0;
            for (int i = 0; i < All.Length; i++) if (Ready(m, i)) n++;
            return n;
        }

        /// <summary>The next reward of a track that hasn't been picked up (-1: all done).</summary>
        public static int Next(Meta m, Track t)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].track == t && !Paid(m, i)) return i;
            return -1;
        }
    }
}

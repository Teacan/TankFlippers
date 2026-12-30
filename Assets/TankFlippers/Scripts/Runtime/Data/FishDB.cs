using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum Water : byte { None, Fresh, Salt, Brackish, /* a terrarium: no water at all */ Land }
    public enum Rarity : byte { Common, Uncommon, Rare, Epic, Legendary }
    public enum FishCat : byte { Normal, Goofy, Absurd, Horror }
    public enum Body : byte { Fish, Eel, Ray, Round, Seahorse, Box, Blob, Shark, Disc, Rock, Bread, Axolotl, Banana }
    public enum Tail : byte { Fork, Round, Fan, Lyre, Sword, Point, Veil, Crescent, Shark, None }
    public enum Dorsal : byte { None, Small, Tall, Sail, Spiky, Long, Streamer }
    public enum Pattern : byte
    {
        Plain, VStripes, HStripes, Spots, Gradient, ClownBands, Patches, NeonLine, Scales, Rainbow, Tiger, Polka, Galaxy, Checker, Barcode,
        Swirl, Mosaic, Bones, Stitches, Bread, Eyespot, Waffle, Speckle, Banded, Traffic, Sandwich
    }

    [Flags]
    public enum Feat : uint
    {
        None = 0, Whiskers = 1, Lure = 2, Spikes = 4, Horn = 8, TopHat = 16, Monocle = 32, Crown = 64, Mustache = 128,
        Sunglasses = 256, Legs = 512, Tentacles = 1024, ExtraEyes = 2048, Teeth = 4096, HumanLips = 8192, Hammer = 16384,
        PartyHat = 32768, Bowtie = 65536, Tie = 131072, Arms = 262144, Gills = 524288, Glow = 1u << 20, TubeSnout = 1u << 21,
        BigJaw = 1u << 22, SadFace = 1u << 23, Halo = 1u << 24, Leaves = 1u << 25, Barreleye = 1u << 26, Sucker = 1u << 27,
        Googly = 1u << 28, Underbite = 1u << 29, Disco = 1u << 30, Zipper = 1u << 31
    }

    public enum Behave : byte
    {
        Normal, Schooling, Bottom, Surface, Skittish, Aggressive, Lazy, Teleport, Still, Spitter, Puffer, Biter
    }

    public class FishSpecies
    {
        public int id;
        public string name, latin, desc;
        public Water water;
        public Rarity rarity;
        public FishCat cat;
        public Body body = Body.Fish;
        public float length = 0.1f, height = 0.32f, width = 0.18f, peak = 0.55f, nose = 0.5f;
        public Tail tail = Tail.Fork;
        public float tailSize = 1f;
        public Dorsal dorsal = Dorsal.Small;
        public float dorsalSize = 1f, finSize = 1f;
        public Color c1 = Color.gray, c2 = Color.white, c3 = Color.black, belly = Color.white, fin = Color.gray;
        public Pattern pattern = Pattern.Plain;
        public float patScale = 1f;
        public Feat feats;
        public float eyeSize = 1f;
        public Behave behave = Behave.Normal;
        public float speed = 1f;
        public int price;
        public float tempC = 25f;
        /// <summary>A land animal (terrariums, CritterDB); null for a fish.</summary>
        public Critter critter;
        /// <summary>A fish modelled in Blender (Resources/Terra, nose at z = 0.5, one unit long) instead of built from its body plan; its
        /// coat.</summary>
        public string blend, skin;
        /// <summary>A colour variant (<see cref="Morphs"/>) and the plain fish it is one of.</summary>
        public Morph morph;
        public FishSpecies root;
        /// <summary>A hybrid: only ever born in somebody's own tank, never for sale, never on a job.</summary>
        public bool bred;
        public FishSpecies Root => root ?? this;
        internal FishSpecies Copy() => (FishSpecies)MemberwiseClone();

        public bool Has(Feat f) => (feats & f) != 0;

        // fluent setters ---------------------------------------------------
        public FishSpecies Shape(Body b, float len, float h, float w, float pk = 0.55f, float ns = 0.5f)
        {
            body = b;
            length = len;
            height = h;
            width = w;
            peak = pk;
            nose = ns;
            return this;
        }

        public FishSpecies T(Tail t, float size = 1f)
        {
            tail = t;
            tailSize = size;
            return this;
        }

        public FishSpecies D(Dorsal d, float size = 1f, float fins = 1f)
        {
            dorsal = d;
            dorsalSize = size;
            finSize = fins;
            return this;
        }

        public FishSpecies Col(string a, string b, string c, string bel = null, string f = null)
        {
            c1 = Mats.Hex(a);
            c2 = Mats.Hex(b);
            c3 = Mats.Hex(c);
            belly = bel != null ? Mats.Hex(bel) : Color.Lerp(c1, Color.white, 0.55f);
            fin = f != null ? Mats.Hex(f) : Color.Lerp(c1, c2, 0.5f);
            return this;
        }

        public FishSpecies P(Pattern p, float s = 1f)
        {
            pattern = p;
            patScale = s;
            return this;
        }

        public FishSpecies F(Feat f) { feats |= f; return this; }

        public FishSpecies B(Behave b, float spd = 1f)
        {
            behave = b;
            speed = spd;
            return this;
        }

        public FishSpecies E(float s) { eyeSize = s; return this; }
        public FishSpecies Pr(int p) { price = p; return this; }

        public string WaterName => water == Water.Fresh ? "Freshwater" : water == Water.Salt ? "Saltwater" : water == Water.Brackish ? "Brackish" : water == Water.Land ? "Terrarium" : "Any";
    }

    public static class FishDB
    {
        public static readonly List<FishSpecies> All = new List<FishSpecies>();
        static readonly Dictionary<int, FishSpecies> byId = new Dictionary<int, FishSpecies>();

        /// <summary>A species by its id; the colour variants (<see cref="Morphs"/>) are made on first use.</summary>
        public static FishSpecies Get(int id)
        {
            if (byId.TryGetValue(id, out var s)) return s;
            int m = id / Morphs.Step;
            if (m < 1 || m > Morphs.Kinds || !byId.TryGetValue(id % Morphs.Step, out s) || s.critter != null) return All[0];
            return byId[id] = Morphs.Make(s, (Morph)m);
        }

        public static int Count => All.Count;

        internal static FishSpecies N(string name, string latin, Water w, Rarity r, FishCat cat, string desc)
        {
            var s = new FishSpecies { id = All.Count, name = name, latin = latin, water = w, rarity = r, cat = cat, desc = desc };
            s.price = r == Rarity.Common ? 12 : r == Rarity.Uncommon ? 45 : r == Rarity.Rare ? 220 : r == Rarity.Epic ? 1100 : 6000;
            s.tempC = w == Water.Salt ? 25.5f : 25f;
            All.Add(s);
            byId[s.id] = s;
            return s;
        }

        const Water Fr = Water.Fresh, Sa = Water.Salt, Br = Water.Brackish;
        const Rarity C = Rarity.Common, U = Rarity.Uncommon, R = Rarity.Rare, E = Rarity.Epic, L = Rarity.Legendary;
        const FishCat Nm = FishCat.Normal, Go = FishCat.Goofy, Ab = FishCat.Absurd, Ho = FishCat.Horror;

        static FishDB()
        {
            // ================================================================ FRESHWATER
            N("Guppy", "Poecilia reticulata", Fr, C, Nm, "The starter fish. Breeds faster than rumours at a family barbecue.")
                .Shape(Body.Fish, 0.07f, 0.3f, 0.17f).T(Tail.Fan, 1.5f).D(Dorsal.Small).Col("#9FB0C0", "#FF7A2F", "#2DD4FF", "#E8EEF2", "#FF5FA2").P(Pattern.Speckle).B(Behave.Normal, 1.2f).Pr(8);
            N("Neon Tetra", "Paracheirodon innesi", Fr, C, Nm, "Comes with built-in RGB lighting. Travels exclusively in gossiping gangs.")
                .Shape(Body.Fish, 0.06f, 0.28f, 0.16f).T(Tail.Fork, 0.9f).Col("#C9D3E0", "#1FD6FF", "#FF2E4D", "#F2F2F2", "#DDE6EE").P(Pattern.NeonLine).B(Behave.Schooling, 1.3f).Pr(6);
            N("Zebra Danio", "Danio rerio", Fr, C, Nm, "Fast, striped and absolutely convinced it is a racehorse.")
                .Shape(Body.Fish, 0.07f, 0.24f, 0.15f, 0.5f, 0.4f).T(Tail.Fork).Col("#E8E1C8", "#244C9A", "#F4E9B0").P(Pattern.HStripes, 1.2f).B(Behave.Schooling, 1.6f).Pr(7);
            N("Goldfish", "Carassius auratus", Fr, C, Nm, "Three-second memory is a myth. It remembers everything you did. Everything.")
                .Shape(Body.Fish, 0.11f, 0.45f, 0.3f, 0.45f, 0.75f).T(Tail.Veil, 1.4f).D(Dorsal.Tall, 0.9f).Col("#FF8A1F", "#FFC24D", "#FF5A1F", "#FFD48A", "#FFA23A").P(Pattern.Scales)
                .B(Behave.Lazy, 0.8f).Pr(10);
            N("Platy", "Xiphophorus maculatus", Fr, C, Nm, "Chunky, cheerful and always hungry. A golden retriever with fins.")
                .Shape(Body.Fish, 0.07f, 0.38f, 0.2f, 0.5f, 0.65f).T(Tail.Round, 0.9f).Col("#FF6A3D", "#FFB347", "#1A1A2E").P(Pattern.Gradient).Pr(8);
            N("Black Molly", "Poecilia sphenops", Fr, C, Nm, "Dresses exclusively in black. Writes poetry nobody reads.")
                .Shape(Body.Fish, 0.08f, 0.34f, 0.2f).T(Tail.Round, 1.1f).D(Dorsal.Sail, 0.8f).Col("#1E1E28", "#34344A", "#5A5A7A", "#2A2A38", "#25253A").P(Pattern.Plain).Pr(9);
            N("Cherry Barb", "Puntius titteya", Fr, C, Nm, "Red, cute and slightly embarrassed about it.")
                .Shape(Body.Fish, 0.06f, 0.32f, 0.17f).T(Tail.Fork).Col("#E8303F", "#FF6B6B", "#7A1520", "#FF9A9A").P(Pattern.NeonLine, 0.6f).B(Behave.Schooling).Pr(8);
            N("Corydoras", "Corydoras aeneus", Fr, C, Nm, "Professional floor vacuum. Winks at you. Seriously, look it up.")
                .Shape(Body.Fish, 0.07f, 0.36f, 0.26f, 0.4f, 0.8f).T(Tail.Fork, 0.8f).D(Dorsal.Tall, 0.8f).Col("#B9A58A", "#5E4E3A", "#2F2A22", "#E9DFCF").P(Pattern.Spots, 1.4f).F(Feat.Whiskers)
                .B(Behave.Bottom, 0.8f).Pr(10);
            N("White Cloud Minnow", "Tanichthys albonubes", Fr, C, Nm, "Survives cold water, bad owners and the occasional existential crisis.")
                .Shape(Body.Fish, 0.05f, 0.24f, 0.14f).T(Tail.Fork).Col("#C8B78F", "#FF6F4F", "#E2D5AE").P(Pattern.NeonLine, 0.5f).B(Behave.Schooling, 1.4f).Pr(6);
            N("Swordtail", "Xiphophorus hellerii", Fr, U, Nm, "Carries a sword. Has never once used it. Mostly for the aesthetic.")
                .Shape(Body.Fish, 0.09f, 0.3f, 0.17f).T(Tail.Sword, 1.4f).Col("#FF5B2E", "#FFCF4F", "#151515").P(Pattern.NeonLine, 0.7f).B(Behave.Normal, 1.3f).Pr(30);
            N("Betta", "Betta splendens", Fr, U, Nm, "A tiny dramatic opera singer that wants to fight its own reflection.")
                .Shape(Body.Fish, 0.08f, 0.3f, 0.17f).T(Tail.Veil, 2.2f).D(Dorsal.Long, 1.4f, 1.6f).Col("#2F3BFF", "#E3264A", "#7F1DFF", "#3448FF", "#E3264A").P(Pattern.Gradient)
                .B(Behave.Aggressive, 0.7f).Pr(40);
            N("Angelfish", "Pterophyllum scalare", Fr, U, Nm, "Elegant, tall and judging your interior design choices.")
                .Shape(Body.Disc, 0.12f, 0.8f, 0.12f, 0.45f, 0.4f).T(Tail.Lyre, 1.2f).D(Dorsal.Streamer, 2.2f, 2.4f).Col("#E8E4D6", "#2A2A2A", "#C9B86E", "#F5F2E8", "#D9D2BE")
                .P(Pattern.VStripes, 0.6f).B(Behave.Lazy, 0.8f).Pr(45);
            N("Dwarf Gourami", "Trichogaster lalius", Fr, U, Nm, "Has whisker-feelers. Uses them to touch things it shouldn't.")
                .Shape(Body.Fish, 0.08f, 0.5f, 0.15f, 0.5f, 0.5f).T(Tail.Round).D(Dorsal.Long, 1f).Col("#FF5E3A", "#2EC6FF", "#B8F0FF").P(Pattern.VStripes, 1.6f).F(Feat.Whiskers).Pr(38);
            N("Bristlenose Pleco", "Ancistrus sp.", Fr, U, Nm, "Eats algae. Looks like a cactus that lost an argument. Your cleaning hero.")
                .Shape(Body.Fish, 0.11f, 0.26f, 0.34f, 0.35f, 0.9f).T(Tail.Fork, 0.9f).D(Dorsal.Sail, 1f).Col("#4A4234", "#6B5F48", "#2A241B", "#7A6D55").P(Pattern.Speckle, 1.5f).F(Feat.Whiskers)
                .B(Behave.Bottom, 0.5f).Pr(40);
            N("Tiger Barb", "Puntigrus tetrazona", Fr, U, Nm, "Nips fins. Pays no rent. Thinks it's a real tiger.")
                .Shape(Body.Fish, 0.07f, 0.45f, 0.18f, 0.5f, 0.55f).T(Tail.Fork).Col("#F2B33D", "#111111", "#E8442E", "#F8DA88", "#E8442E").P(Pattern.Tiger, 1f).B(Behave.Aggressive, 1.4f).Pr(32);
            N("Boesemani Rainbowfish", "Melanotaenia boesemani", Fr, U, Nm, "Half blue, half orange, fully confused about which team it supports.")
                .Shape(Body.Fish, 0.1f, 0.42f, 0.16f, 0.6f, 0.45f).T(Tail.Fork).Col("#2E5BFF", "#FF8A1F", "#FFD84D").P(Pattern.Gradient, -1f).B(Behave.Schooling, 1.2f).Pr(42);
            N("Kuhli Loach", "Pangio kuhlii", Fr, U, Nm, "A noodle with ambition. Disappears the moment you need to count it.")
                .Shape(Body.Eel, 0.1f, 0.1f, 0.1f).T(Tail.Round, 0.5f).D(Dorsal.None).Col("#F5A623", "#2B1D12", "#FFD27A").P(Pattern.Banded, 1.6f).F(Feat.Whiskers).B(Behave.Bottom, 0.9f).Pr(35);
            N("German Blue Ram", "Mikrogeophagus ramirezi", Fr, U, Nm, "Small, sparkly and extremely sensitive about water quality. Like a sommelier.")
                .Shape(Body.Fish, 0.07f, 0.48f, 0.17f, 0.45f, 0.55f).T(Tail.Round).D(Dorsal.Spiky, 1f).Col("#F5D04A", "#2F8BFF", "#121212", "#FF8A5B").P(Pattern.Speckle, 2f).Pr(50);
            N("Discus", "Symphysodon sp.", Fr, R, Nm, "King of the aquarium. A dinner plate with feelings and a skincare routine.")
                .Shape(Body.Disc, 0.15f, 0.95f, 0.12f, 0.5f, 0.6f).T(Tail.Round, 0.7f).D(Dorsal.Long, 0.8f).Col("#2DB7C9", "#E8572A", "#FFD480").P(Pattern.Swirl, 1.2f).B(Behave.Lazy, 0.7f).Pr(260);
            N("Oscar", "Astronotus ocellatus", Fr, R, Nm, "Big, smart, pouty. Will rearrange your decorations out of spite.")
                .Shape(Body.Fish, 0.22f, 0.45f, 0.22f, 0.45f, 0.7f).T(Tail.Round).D(Dorsal.Long, 0.8f).Col("#3B3B3B", "#FF6B1A", "#1C1C1C", "#5A4A3A").P(Pattern.Eyespot).B(Behave.Normal, 0.9f)
                .Pr(180);
            N("Red-bellied Piranha", "Pygocentrus nattereri", Fr, R, Nm, "Mostly misunderstood. Partly teeth. Do not offer fingers.")
                .Shape(Body.Fish, 0.18f, 0.55f, 0.18f, 0.5f, 0.75f).T(Tail.Fork).Col("#8A949E", "#E33A2C", "#4E5660", "#E33A2C").P(Pattern.Speckle).F(Feat.Teeth | Feat.Underbite).B(Behave.Biter, 1.3f)
                .Pr(240);
            N("Clown Loach", "Chromobotia macracanthus", Fr, R, Nm, "Sleeps on its side like a dead fish purely to give owners heart attacks.")
                .Shape(Body.Fish, 0.14f, 0.3f, 0.2f, 0.45f, 0.65f).T(Tail.Fork).Col("#FF9E1B", "#141414", "#E6401E").P(Pattern.Banded, 0.55f).F(Feat.Whiskers).B(Behave.Bottom, 1.1f).Pr(160);
            N("Black Ghost Knifefish", "Apteronotus albifrons", Fr, R, Nm, "Swims backwards when it feels like it. Locals believe it carries spirits.")
                .Shape(Body.Eel, 0.22f, 0.16f, 0.1f, 0.6f, 0.4f).T(Tail.Point, 0.6f).D(Dorsal.None).Col("#121218", "#E8E8E8", "#1E1E28").P(Pattern.Banded, 0.15f).B(Behave.Skittish, 1.1f).Pr(210);
            N("Koi", "Cyprinus rubrofuscus", Fr, R, Nm, "Each one is a living painting. Several are worth more than your van.")
                .Shape(Body.Fish, 0.3f, 0.28f, 0.22f, 0.45f, 0.6f).T(Tail.Fork, 1.1f).D(Dorsal.Long, 0.7f).Col("#F7F3EA", "#F23A1F", "#1B1B1B", "#FFFFFF").P(Pattern.Patches, 1f).F(Feat.Whiskers)
                .B(Behave.Lazy, 0.8f).Pr(320);
            N("Electric Eel", "Electrophorus electricus", Fr, E, Nm, "600 volts of attitude. Technically a knifefish. Do not tell it that.")
                .Shape(Body.Eel, 0.45f, 0.12f, 0.12f, 0.5f, 0.7f).T(Tail.Point).D(Dorsal.None).Col("#2D3A2A", "#F2C94C", "#1B231A").P(Pattern.Speckle, 0.6f).F(Feat.Glow).B(Behave.Biter, 0.8f)
                .Pr(1400);
            N("Silver Arowana", "Osteoglossum bicirrhosum", Fr, E, Nm, "A jumping dragon from the Amazon. Can leap out of tanks. Close the lid.")
                .Shape(Body.Fish, 0.45f, 0.2f, 0.12f, 0.4f, 0.25f).T(Tail.Round, 0.8f).D(Dorsal.Long, 0.6f).Col("#DDE3EA", "#9FB0C4", "#F2D7A8").P(Pattern.Scales, 0.7f)
                .F(Feat.Whiskers | Feat.Underbite).B(Behave.Surface, 1.1f).Pr(1300);
            N("Dragon Arowana", "Scleropages formosus", Fr, L, Nm, "Brings luck, prosperity and an insurance premium. Shimmers like a dragon hoard.")
                .Shape(Body.Fish, 0.5f, 0.22f, 0.12f, 0.4f, 0.25f).T(Tail.Round, 0.9f).D(Dorsal.Long, 0.6f).Col("#E8361E", "#FFC14D", "#8A0E0E").P(Pattern.Scales, 0.6f)
                .F(Feat.Whiskers | Feat.Underbite | Feat.Glow).B(Behave.Surface, 1f).Pr(9000);
            N("Axolotl", "Ambystoma mexicanum", Fr, E, Go, "Technically not a fish. Smiles permanently. Regrows limbs out of pure positivity.")
                .Shape(Body.Axolotl, 0.18f, 0.24f, 0.26f, 0.35f, 0.95f).T(Tail.Point, 1.2f).D(Dorsal.None).Col("#FFB3C7", "#FF6F9A", "#FF4F87").P(Pattern.Plain).F(Feat.Gills | Feat.Legs).E(0.8f)
                .B(Behave.Lazy, 0.5f).Pr(950);

            // ================================================================ SALTWATER
            N("Clownfish", "Amphiprion ocellaris", Sa, C, Nm, "Not actually funny. Has been asked to tell a joke 4,000 times. Please stop.")
                .Shape(Body.Fish, 0.08f, 0.42f, 0.22f, 0.45f, 0.75f).T(Tail.Round, 1f).D(Dorsal.Spiky, 0.8f).Col("#FF7A12", "#FFFFFF", "#141414", "#FF9E4A", "#FF7A12").P(Pattern.ClownBands)
                .B(Behave.Normal, 1.1f).Pr(18);
            N("Blue Damselfish", "Chrysiptera cyanea", Sa, C, Nm, "Electric blue and secretly the most aggressive fish in the tank.")
                .Shape(Body.Fish, 0.06f, 0.4f, 0.18f).T(Tail.Fork).Col("#1F6BFF", "#55B6FF", "#0E2F80", "#4D8CFF").P(Pattern.Gradient).B(Behave.Aggressive, 1.3f).Pr(10);
            N("Royal Gramma", "Gramma loreto", Sa, C, Nm, "Purple on the front, yellow on the back. Mullet energy.")
                .Shape(Body.Fish, 0.07f, 0.32f, 0.16f).T(Tail.Round).D(Dorsal.Long).Col("#9B2DFF", "#FFD21F", "#2A0E4F").P(Pattern.Gradient, 2f).Pr(16);
            N("Green Chromis", "Chromis viridis", Sa, C, Nm, "Shimmering green. Basically a schooling glow stick.")
                .Shape(Body.Fish, 0.06f, 0.42f, 0.18f).T(Tail.Fork, 1.1f).Col("#59E0B5", "#BFFFF0", "#1C8F78").P(Pattern.Gradient, -1f).B(Behave.Schooling, 1.3f).Pr(9);
            N("Yellow Tang", "Zebrasoma flavescens", Sa, U, Nm, "A swimming lemon with a scalpel on its tail. Sour attitude included.")
                .Shape(Body.Disc, 0.14f, 0.85f, 0.12f, 0.5f, 0.3f).T(Tail.Round, 0.8f).D(Dorsal.Long, 0.8f).Col("#FFE11F", "#FFF27A", "#E8B400").P(Pattern.Plain).F(Feat.TubeSnout)
                .B(Behave.Normal, 1.1f).Pr(60);
            N("Blue Tang", "Paracanthurus hepatus", Sa, U, Nm, "Bright blue with a yellow tail. Forgets where it parked. Every single time.")
                .Shape(Body.Fish, 0.15f, 0.55f, 0.16f, 0.5f, 0.55f).T(Tail.Fork, 1f).D(Dorsal.Long, 0.8f).Col("#1E4FFF", "#111111", "#FFD21F", "#4F84FF", "#1E4FFF").P(Pattern.Swirl, 0.5f)
                .B(Behave.Normal, 1.2f).Pr(70);
            N("Firefish Goby", "Nemateleotris magnifica", Sa, U, Nm, "Has a giant antenna fin. Receives mostly static and conspiracy podcasts.")
                .Shape(Body.Fish, 0.07f, 0.22f, 0.14f).T(Tail.Lyre).D(Dorsal.Streamer, 1.8f).Col("#FFF3E0", "#FF4E2E", "#9B2DFF").P(Pattern.Gradient, 2f).B(Behave.Skittish, 1.3f).Pr(48);
            N("Six-line Wrasse", "Pseudocheilinus hexataenia", Sa, U, Nm, "Six stripes, zero chill. Will snoop through every rock you own.")
                .Shape(Body.Fish, 0.07f, 0.3f, 0.16f).T(Tail.Round).Col("#7A3DFF", "#FF8A1F", "#2EC4FF").P(Pattern.HStripes, 1.5f).B(Behave.Skittish, 1.4f).Pr(40);
            N("Banggai Cardinal", "Pterapogon kauderni", Sa, U, Nm, "Dad carries the eggs in his mouth. Has not spoken in weeks.")
                .Shape(Body.Fish, 0.08f, 0.55f, 0.16f).T(Tail.Lyre, 1.1f).D(Dorsal.Streamer, 1.4f, 1.4f).Col("#E8E8E8", "#141414", "#FFFFFF").P(Pattern.VStripes, 0.4f).B(Behave.Lazy, 0.6f).Pr(45);
            N("Coral Beauty", "Centropyge bispinosa", Sa, U, Nm, "Small angelfish. Big influencer energy. Posts a lot.")
                .Shape(Body.Fish, 0.08f, 0.5f, 0.17f, 0.5f, 0.6f).T(Tail.Round).D(Dorsal.Long).Col("#3B4CFF", "#FF7A1F", "#FFD44D").P(Pattern.Swirl, 1.5f).Pr(55);
            N("Mandarin Dragonet", "Synchiropus splendidus", Sa, R, Nm, "Looks like someone screensaver-ed a fish. Eats only tiny live bugs. High maintenance.")
                .Shape(Body.Fish, 0.07f, 0.32f, 0.28f, 0.35f, 0.7f).T(Tail.Round).D(Dorsal.Sail, 1.1f).Col("#FF7A1F", "#2F6BFF", "#2EE6C9").P(Pattern.Swirl, 2f).E(1.4f).B(Behave.Bottom, 0.6f).Pr(190);
            N("Lionfish", "Pterois volitans", Sa, R, Nm, "Gorgeous, venomous and invading the Caribbean one buffet at a time.")
                .Shape(Body.Fish, 0.2f, 0.35f, 0.2f).T(Tail.Round).D(Dorsal.Spiky, 2.2f, 2.5f).Col("#F2E8DC", "#B3261E", "#4A1410").P(Pattern.VStripes, 1.8f).F(Feat.Spikes).B(Behave.Biter, 0.6f)
                .Pr(260);
            N("Pufferfish", "Arothron nigropunctatus", Sa, R, Nm, "Inflates when stressed. Relatable. Do not stress the puffer.")
                .Shape(Body.Round, 0.14f, 0.7f, 0.65f, 0.5f, 0.85f).T(Tail.Round, 0.7f).D(Dorsal.Small, 0.6f).Col("#E8DCC0", "#5A4A3A", "#2F2820", "#F7F0E0").P(Pattern.Spots, 1.4f).F(Feat.Spikes)
                .E(1.4f).B(Behave.Puffer, 0.6f).Pr(200);
            N("Moorish Idol", "Zanclus cornutus", Sa, R, Nm, "Fussy, fabulous and famously impossible to keep alive. Diva of the reef.")
                .Shape(Body.Disc, 0.16f, 0.9f, 0.1f, 0.45f, 0.2f).T(Tail.Fork, 0.8f).D(Dorsal.Streamer, 2.8f).Col("#F2EEDF", "#141414", "#FFD21F").P(Pattern.VStripes, 0.45f).F(Feat.TubeSnout)
                .B(Behave.Normal, 1f).Pr(300);
            N("Copperband Butterfly", "Chelmon rostratus", Sa, R, Nm, "Uses its tweezers-nose to eat pests. Basically a tiny doctor.")
                .Shape(Body.Disc, 0.13f, 0.75f, 0.11f).T(Tail.Round, 0.7f).D(Dorsal.Long).Col("#F7F3E3", "#E87C1E", "#141414").P(Pattern.VStripes, 0.6f).F(Feat.TubeSnout).Pr(230);
            N("Picasso Triggerfish", "Rhinecanthus aculeatus", Sa, R, Nm, "Painted by a toddler with expensive taste. Grunts when annoyed.")
                .Shape(Body.Fish, 0.18f, 0.48f, 0.18f, 0.45f, 0.35f).T(Tail.Round).D(Dorsal.Spiky, 0.8f).Col("#E8DFC8", "#2F6BFF", "#E8442E").P(Pattern.Mosaic, 1f).B(Behave.Aggressive, 1f).Pr(240);
            N("Snowflake Moray", "Echidna nebulosa", Sa, R, Nm, "Opens and closes its mouth to breathe. Looks like it's always about to insult you.")
                .Shape(Body.Eel, 0.4f, 0.12f, 0.1f, 0.5f, 0.6f).T(Tail.Point).D(Dorsal.None).Col("#F2EEDD", "#141414", "#F2D24D").P(Pattern.Patches, 1.8f).F(Feat.Teeth).B(Behave.Bottom, 0.6f).Pr(280);
            N("Flame Angelfish", "Centropyge loricula", Sa, R, Nm, "Burning red with black stripes. Hot to the touch. (Not really.)")
                .Shape(Body.Fish, 0.09f, 0.52f, 0.17f).T(Tail.Round).D(Dorsal.Long).Col("#FF2E1F", "#FF8A1F", "#141414").P(Pattern.VStripes, 1.4f).Pr(290);
            N("Seahorse", "Hippocampus kuda", Sa, E, Nm, "Dad gives birth. Swims like a chess piece in a bathtub. Terrible at races.")
                .Shape(Body.Seahorse, 0.16f, 0.3f, 0.2f).T(Tail.None).D(Dorsal.Small, 0.8f).Col("#F2B31F", "#FFD86B", "#B37A0E").P(Pattern.Speckle, 1f).F(Feat.TubeSnout).B(Behave.Lazy, 0.4f).Pr(900);
            N("Blue Ribbon Eel", "Rhinomuraena quaesita", Sa, E, Nm, "Neon blue ribbon with a yellow party face. Permanently shocked expression.")
                .Shape(Body.Eel, 0.45f, 0.06f, 0.06f).T(Tail.Point).D(Dorsal.Long, 0.5f).Col("#1E4FFF", "#FFE11F", "#0B1F66").P(Pattern.Gradient, 3f).F(Feat.Whiskers).B(Behave.Bottom, 0.5f).Pr(1200);
            N("Emperor Angelfish", "Pomacanthus imperator", Sa, E, Nm, "Wears royal blue and gold stripes. Expects to be addressed as 'Your Majesty'.")
                .Shape(Body.Fish, 0.25f, 0.6f, 0.16f, 0.5f, 0.55f).T(Tail.Round).D(Dorsal.Long).Col("#1E3DFF", "#FFD21F", "#0A0A33").P(Pattern.HStripes, 2.4f).Pr(1500);
            N("Bamboo Shark", "Chiloscyllium punctatum", Sa, E, Nm, "A shark you can keep at home. Just don't tell your landlord.")
                .Shape(Body.Shark, 0.55f, 0.16f, 0.16f, 0.35f, 0.5f).T(Tail.Shark, 0.9f).D(Dorsal.Small, 1.2f).Col("#9E8E70", "#5E4E38", "#D9CCB0").P(Pattern.Banded, 0.8f).F(Feat.Whiskers)
                .B(Behave.Bottom, 0.6f).Pr(1800);
            N("Spotted Eagle Ray", "Aetobatus narinari", Sa, E, Nm, "Flies through water like a polka-dot stealth bomber.")
                .Shape(Body.Ray, 0.45f, 0.1f, 1.4f).T(Tail.Point, 2.2f).D(Dorsal.None).Col("#1E2A44", "#F7F7F7", "#E8ECF2", "#F2F4F7").P(Pattern.Polka, 1.2f).B(Behave.Normal, 0.7f).Pr(2000);
            N("Peppermint Angelfish", "Paracentropyge boylei", Sa, L, Nm, "Lives so deep that seeing one in person is basically a myth. Smells faintly minty.")
                .Shape(Body.Fish, 0.09f, 0.5f, 0.17f).T(Tail.Round).D(Dorsal.Long).Col("#FF2E2E", "#FFFFFF", "#B30E1E").P(Pattern.VStripes, 1.6f).F(Feat.Glow).Pr(12000);
            N("Leafy Seadragon", "Phycodurus eques", Sa, L, Nm, "A seahorse that dressed up as a salad. Nobody has the heart to tell it.")
                .Shape(Body.Seahorse, 0.3f, 0.2f, 0.15f).T(Tail.None).D(Dorsal.Small).Col("#E8A33A", "#6BB84A", "#F2D27A").P(Pattern.Speckle).F(Feat.Leaves | Feat.TubeSnout).B(Behave.Lazy, 0.3f)
                .Pr(9500);

            // ================================================================ BRACKISH
            N("Figure-8 Puffer", "Dichotomyctere ocellatus", Br, U, Nm, "Has a figure-eight on its back. Insists it's a lucky number.")
                .Shape(Body.Round, 0.07f, 0.6f, 0.55f, 0.45f, 0.8f).T(Tail.Round, 0.7f).Col("#3F4A1E", "#F2D24D", "#F7F7E8").P(Pattern.Swirl, 1.6f).E(1.3f).B(Behave.Puffer, 0.8f).Pr(55);
            N("Archerfish", "Toxotes jaculatrix", Br, R, Nm, "Spits water jets at bugs. And at cleaners. Mostly at cleaners.")
                .Shape(Body.Fish, 0.16f, 0.4f, 0.17f, 0.55f, 0.3f).T(Tail.Round).Col("#D9DCD0", "#141414", "#F2F2E8").P(Pattern.Patches, 0.8f).F(Feat.Underbite).E(1.3f).B(Behave.Spitter, 1f).Pr(230);
            N("Mudskipper", "Periophthalmus barbarus", Br, R, Go, "Walks on land, breathes air, and believes it's the next step of evolution.")
                .Shape(Body.Fish, 0.12f, 0.26f, 0.22f, 0.3f, 0.95f).T(Tail.Round, 0.8f).D(Dorsal.Sail, 1.2f).Col("#7A6A4A", "#2EC6FF", "#4A3E2A").P(Pattern.Speckle, 1.5f).F(Feat.Legs).E(1.5f)
                .B(Behave.Surface, 0.8f).Pr(210);
            N("Bumblebee Goby", "Brachygobius doriae", Br, U, Nm, "Striped like a bee. Cannot fly. Cannot sting. Can disappoint.")
                .Shape(Body.Fish, 0.04f, 0.3f, 0.24f, 0.4f, 0.85f).T(Tail.Round).Col("#FFD21F", "#141414", "#FFE87A").P(Pattern.Banded, 1f).B(Behave.Bottom, 0.9f).Pr(35);

            // ================================================================ GOOFY / ABSURD
            N("Breadfish", "Panis natans", Fr, R, Ab, "It is a loaf of bread. It is also a fish. Contains gluten. Do not toast.")
                .Shape(Body.Bread, 0.16f, 0.6f, 0.5f).T(Tail.Fork, 0.7f).D(Dorsal.None).Col("#E8B26A", "#A8652A", "#FFE3B0", "#F7DDB0", "#C98A44").P(Pattern.Bread).E(0.9f).B(Behave.Lazy, 0.6f)
                .Pr(350);
            N("Sir Reginald Gillsworth III", "Piscis aristocraticus", Sa, E, Go, "Heir to a vast kelp fortune. Requires afternoon tea and a properly heated tank.")
                .Shape(Body.Fish, 0.14f, 0.42f, 0.2f, 0.5f, 0.6f).T(Tail.Lyre).D(Dorsal.Small).Col("#5B3FA8", "#E8D7A8", "#1E1E2A").P(Pattern.Scales).F(Feat.TopHat | Feat.Monocle | Feat.Mustache)
                .B(Behave.Lazy, 0.6f).Pr(1600);
            N("Googly Gus", "Oculus maximus", Fr, U, Go, "Bought his eyes at a craft store. Sees everything. Understands nothing.")
                .Shape(Body.Fish, 0.09f, 0.45f, 0.25f, 0.5f, 0.75f).T(Tail.Round).Col("#FFB31F", "#FF5F2E", "#FFE07A").P(Pattern.Plain).F(Feat.Googly).E(2.2f).B(Behave.Normal, 1f).Pr(60);
            N("Disco Guppy", "Poecilia boogie", Fr, R, Go, "Changes colour to the beat. There is no beat. It hears one anyway.")
                .Shape(Body.Fish, 0.09f, 0.32f, 0.17f).T(Tail.Fan, 1.7f).D(Dorsal.Small).Col("#FF2EC4", "#2EF2FF", "#FFE11F").P(Pattern.Rainbow, 1.5f).F(Feat.Sunglasses | Feat.Disco)
                .B(Behave.Normal, 1.5f).Pr(380);
            N("A Rock", "Lapis lapis", Fr, C, Ab, "Customer insists it is a fish. It has googly eyes. Never moves. Very low maintenance.")
                .Shape(Body.Rock, 0.12f, 0.6f, 0.7f).T(Tail.None).D(Dorsal.None).Col("#7E7E86", "#5E5E66", "#9A9AA2").P(Pattern.Speckle, 2f).F(Feat.Googly).E(1.2f).B(Behave.Still, 0f).Pr(5);
            N("Bananafish", "Musa pisces", Sa, U, Ab, "A perfect day for it. 13% potassium by weight. Ripens slowly in salt water.")
                .Shape(Body.Banana, 0.18f, 0.22f, 0.22f).T(Tail.Fork, 0.6f).D(Dorsal.None).Col("#FFE14D", "#E8C21F", "#4A3A1A").P(Pattern.Speckle, 0.6f).E(0.9f).B(Behave.Normal, 0.9f).Pr(70);
            N("Barcode Tetra", "Paracheirodon scanmei", Fr, R, Ab, "Scans as a can of beans at most supermarkets. Ask about our loyalty programme.")
                .Shape(Body.Fish, 0.08f, 0.32f, 0.16f).T(Tail.Fork).Col("#F7F7F7", "#141414", "#DDDDDD").P(Pattern.Barcode, 1f).B(Behave.Schooling, 1.3f).Pr(260);
            N("Quantum Guppy", "Poecilia schrodingeri", Fr, E, Ab, "Exists in all tanks at once until observed. Extremely hard to net. Probably.")
                .Shape(Body.Fish, 0.08f, 0.3f, 0.17f).T(Tail.Fan, 1.5f).Col("#7AF7FF", "#C266FF", "#FFFFFF").P(Pattern.Galaxy, 1f).F(Feat.Glow).B(Behave.Teleport, 1.4f).Pr(1500);
            N("Gym Bass", "Micropterus swolius", Fr, R, Go, "Never skips fin day. Asks if you even lift. Drinks protein algae shakes.")
                .Shape(Body.Fish, 0.18f, 0.42f, 0.24f).T(Tail.Fork).D(Dorsal.Spiky).Col("#5E7A3A", "#C9D98A", "#2F3F1A", "#E8EEC8").P(Pattern.Patches, 0.7f).F(Feat.Arms | Feat.Underbite)
                .B(Behave.Aggressive, 1.2f).Pr(420);
            N("Lost Sock Eel", "Anguilla tibialis", Fr, U, Ab, "Where your missing socks go. Matches nothing. Smells faintly of dryer.")
                .Shape(Body.Eel, 0.28f, 0.12f, 0.12f).T(Tail.Round, 0.5f).D(Dorsal.None).Col("#FF4E6A", "#FFFFFF", "#2E6BFF").P(Pattern.Banded, 2.2f).B(Behave.Bottom, 0.8f).Pr(55);
            N("Cubefish", "Ostracion perfectus", Sa, R, Ab, "A boxfish that took geometry class very seriously. Perfectly 90 degrees.")
                .Shape(Body.Box, 0.12f, 0.8f, 0.8f).T(Tail.Round, 0.7f).D(Dorsal.None).Col("#FFE11F", "#141414", "#FFF4A8").P(Pattern.Polka, 2f).E(1.2f).B(Behave.Lazy, 0.7f).Pr(280);
            N("Waffle Ray", "Dasyatis wafflus", Sa, R, Ab, "Breakfast-patterned stingray. Pairs well with maple syrup. Please don't.")
                .Shape(Body.Ray, 0.3f, 0.1f, 1.1f).T(Tail.Point, 1.8f).D(Dorsal.None).Col("#E8B05A", "#B87A2A", "#FFF0C8", "#F7E2B0").P(Pattern.Waffle, 1f).B(Behave.Bottom, 0.6f).Pr(330);
            N("Party Puffer", "Arothron fiesta", Sa, E, Go, "Inflates when happy. Brings its own hat. Leaves confetti everywhere.")
                .Shape(Body.Round, 0.14f, 0.7f, 0.65f, 0.5f, 0.85f).T(Tail.Round, 0.7f).Col("#FF7AC4", "#FFE11F", "#2EC6FF").P(Pattern.Polka, 1.6f).F(Feat.PartyHat | Feat.Spikes).E(1.3f)
                .B(Behave.Puffer, 0.8f).Pr(1300);
            N("Business Carp", "Cyprinus corporatus", Fr, E, Go, "Has a meeting at 3. Has a meeting at 4. Is, in fact, always in a meeting.")
                .Shape(Body.Fish, 0.22f, 0.32f, 0.22f).T(Tail.Fork).D(Dorsal.Small).Col("#7A8A9E", "#E8E8E8", "#1E2A44").P(Pattern.Scales).F(Feat.Tie | Feat.Sunglasses | Feat.Whiskers)
                .B(Behave.Normal, 1.1f).Pr(1200);
            N("Kingfish", "Rex aquaticus", Sa, L, Go, "Rules a kingdom of three shrimp and a plastic castle. Demands tribute.")
                .Shape(Body.Fish, 0.18f, 0.42f, 0.2f).T(Tail.Lyre, 1.2f).D(Dorsal.Tall).Col("#FFC21F", "#FFE87A", "#B37A0E").P(Pattern.Scales).F(Feat.Crown | Feat.Glow).B(Behave.Lazy, 0.8f).Pr(7500);
            N("Blobfish", "Psychrolutes marcidus", Sa, R, Go, "Voted ugliest animal on Earth. Took it personally. Has been sad ever since.")
                .Shape(Body.Blob, 0.16f, 0.6f, 0.6f, 0.6f, 1f).T(Tail.Round, 0.5f).D(Dorsal.None).Col("#F2A6B0", "#E88A96", "#FFC9D0").P(Pattern.Plain).F(Feat.SadFace).E(0.7f).B(Behave.Lazy, 0.3f)
                .Pr(380);
            N("Halo Tetra", "Paracheirodon angelicus", Fr, E, Go, "So pure that algae refuses to grow near it. Hums softly in C major.")
                .Shape(Body.Fish, 0.07f, 0.3f, 0.16f).T(Tail.Fork).Col("#FFFFFF", "#FFE9A8", "#BFE8FF").P(Pattern.Gradient).F(Feat.Halo | Feat.Glow).B(Behave.Schooling, 1f).Pr(1100);
            N("Toastfin", "Panis tostus", Fr, U, Ab, "Breadfish's sibling who got too close to the heater. Crunchy.")
                .Shape(Body.Bread, 0.12f, 0.5f, 0.45f).T(Tail.Fork, 0.6f).D(Dorsal.None).Col("#B8702A", "#6B3A12", "#E8B26A", "#D9A060", "#8A4E1E").P(Pattern.Bread).B(Behave.Normal, 0.8f).Pr(75);
            N("Unicorn Tang", "Naso unicornis", Sa, R, Go, "Has a horn. Believes in itself. Mostly uses the horn to open snack bags.")
                .Shape(Body.Fish, 0.2f, 0.5f, 0.15f, 0.5f, 0.4f).T(Tail.Lyre, 1.2f).D(Dorsal.Long).Col("#8AA4C9", "#FFB8E8", "#4A5A7A").P(Pattern.Gradient).F(Feat.Horn).B(Behave.Normal, 1.1f).Pr(260);
            N("Hammerhead Minnow", "Sphyrna minima", Fr, R, Go, "A hammerhead shark, but tiny and adorable. Still thinks it's terrifying.")
                .Shape(Body.Shark, 0.12f, 0.2f, 0.18f, 0.4f, 0.5f).T(Tail.Shark).D(Dorsal.Tall).Col("#8A9AAE", "#D8E2EE", "#4A5668").P(Pattern.Gradient, -1f).F(Feat.Hammer).B(Behave.Normal, 1.4f)
                .Pr(300);
            N("Pancake Flounder", "Platichthys flapjack", Sa, U, Ab, "Both eyes on one side. Flat as a pancake. Tastes like regret.")
                .Shape(Body.Ray, 0.2f, 0.08f, 0.7f).T(Tail.Round, 0.8f).D(Dorsal.None).Col("#C9A878", "#8A6A42", "#E8D2A8").P(Pattern.Speckle, 1.4f).E(1.3f).B(Behave.Bottom, 0.5f).Pr(60);

            // ================================================================ HORROR
            N("Human-Teeth Pacu", "Piaractus sorrisus", Fr, R, Ho, "It has human teeth. Straight, white, recently flossed. Smiles when you sleep.")
                .Shape(Body.Fish, 0.25f, 0.55f, 0.2f, 0.5f, 0.75f).T(Tail.Fork).Col("#6E7880", "#C9443A", "#3A4048").P(Pattern.Speckle).F(Feat.HumanLips | Feat.Teeth).B(Behave.Normal, 0.8f).Pr(420);
            N("Abyssal Angler", "Melanocetus profundus", Sa, E, Ho, "Its little light says 'come closer'. Do not come closer.")
                .Shape(Body.Round, 0.2f, 0.65f, 0.55f, 0.6f, 1f).T(Tail.Round, 0.6f).D(Dorsal.None).Col("#1A1420", "#3A2A44", "#0A080E").P(Pattern.Speckle, 1f)
                .F(Feat.Lure | Feat.Teeth | Feat.BigJaw | Feat.Glow).E(0.5f).B(Behave.Biter, 0.5f).Pr(1700);
            N("The Gazer", "Oculus innumerabilis", Fr, E, Ho, "Covered in eyes. All of them are looking at you. Even the ones on the back.")
                .Shape(Body.Round, 0.16f, 0.7f, 0.7f, 0.5f, 0.9f).T(Tail.Fan, 0.9f).Col("#5A3A5E", "#E8D7E8", "#2A1A2E").P(Pattern.Speckle).F(Feat.ExtraEyes).E(1.2f).B(Behave.Lazy, 0.6f).Pr(1650);
            N("Stitchfin", "Piscis frankensteinii", Fr, R, Ho, "Assembled from leftover fish parts in a basement. Surprisingly friendly.")
                .Shape(Body.Fish, 0.16f, 0.4f, 0.2f).T(Tail.Fork).D(Dorsal.Spiky).Col("#7A9A6A", "#C9A8A0", "#4A3A3A").P(Pattern.Stitches, 1f).F(Feat.Zipper).B(Behave.Normal, 0.9f).Pr(400);
            N("Bone Koi", "Cyprinus skeletalis", Fr, E, Ho, "Just bones. Still swims. Still hungry. Nobody knows what it eats.")
                .Shape(Body.Fish, 0.3f, 0.28f, 0.2f).T(Tail.Fork, 1.1f).D(Dorsal.Long, 0.6f).Col("#1A1A22", "#EDE6D6", "#0A0A10").P(Pattern.Bones, 1f).F(Feat.Glow).B(Behave.Normal, 0.8f).Pr(1900);
            N("Lamprey Lord", "Petromyzon rex", Sa, R, Ho, "A mouth like a drain full of teeth. Kisses you on the glass. Every day.")
                .Shape(Body.Eel, 0.35f, 0.1f, 0.1f).T(Tail.Point).D(Dorsal.Small, 0.5f).Col("#4A4E3A", "#8A8A6A", "#2A2E1E").P(Pattern.Speckle, 0.8f).F(Feat.Sucker | Feat.Teeth).E(0.6f)
                .B(Behave.Biter, 0.9f).Pr(380);
            N("Mimic Goldfish", "Carassius impostor", Fr, L, Ho, "Looks exactly like a normal goldfish. Isn't. Its jaw unhinges to 180 degrees.")
                .Shape(Body.Fish, 0.12f, 0.45f, 0.3f, 0.45f, 0.75f).T(Tail.Veil, 1.4f).D(Dorsal.Tall, 0.9f).Col("#FF8A1F", "#FFC24D", "#FF5A1F", "#FFD48A", "#FFA23A").P(Pattern.Scales)
                .F(Feat.BigJaw | Feat.Teeth).B(Behave.Biter, 1f).Pr(8800);
            N("Void Tetra", "Nihil natans", Fr, L, Ho, "A hole in reality shaped like a tetra. Its eyes glow. Your reflection blinks first.")
                .Shape(Body.Fish, 0.08f, 0.3f, 0.16f).T(Tail.Fork).Col("#040406", "#0A0A12", "#000000", "#050508", "#08080E").P(Pattern.Galaxy, 0.6f).F(Feat.Glow).E(1.2f).B(Behave.Teleport, 1f)
                .Pr(11000);
            N("Goblin Shark", "Mitsukurina owstoni", Sa, E, Ho, "Its jaw launches out of its face like a slingshot. Pink. Why is it pink.")
                .Shape(Body.Shark, 0.6f, 0.15f, 0.14f, 0.4f, 0.2f).T(Tail.Shark, 1.1f).D(Dorsal.Small).Col("#E8A0A8", "#C97880", "#F7C8CC").P(Pattern.Plain).F(Feat.BigJaw | Feat.Teeth | Feat.Horn)
                .E(0.5f).B(Behave.Biter, 0.7f).Pr(2100);
            N("Barreleye", "Macropinna microstoma", Sa, E, Ho, "Has a see-through head with glowing green eyes inside. It can see you thinking.")
                .Shape(Body.Fish, 0.14f, 0.3f, 0.2f).T(Tail.Fork).Col("#3A3A44", "#8AA0B0", "#1A1A22").P(Pattern.Speckle).F(Feat.Barreleye | Feat.Glow).E(0.6f).B(Behave.Lazy, 0.6f).Pr(1750);
            N("Tentacled Horror", "Cthulhuichthys", Sa, L, Ho, "Ph'nglui mglw'nafh... sorry, it was talking. Feed it on time.")
                .Shape(Body.Round, 0.22f, 0.65f, 0.6f, 0.55f, 0.9f).T(Tail.None).D(Dorsal.None).Col("#2E4A3A", "#6A8A5A", "#122218").P(Pattern.Speckle).F(Feat.Tentacles | Feat.Glow | Feat.ExtraEyes)
                .E(0.8f).B(Behave.Lazy, 0.5f).Pr(10500);
            N("Toothy Tetra", "Paracheirodon dentatus", Fr, U, Ho, "Small, schooling, smiling. The smile is the problem.")
                .Shape(Body.Fish, 0.07f, 0.3f, 0.16f).T(Tail.Fork).Col("#8A8A9A", "#FF3A4A", "#2A2A3A").P(Pattern.NeonLine).F(Feat.HumanLips | Feat.Teeth).B(Behave.Schooling, 1.2f).Pr(65);

            // ================================================================ BOSS
            N("Leviathan Guppy", "Poecilia gigantea", Sa, L, Ab, "Was once a normal guppy. AquaCorp fed it 'Growth Formula X'. Now it's the size of a car.")
                .Shape(Body.Fish, 2.6f, 0.32f, 0.18f).T(Tail.Fan, 1.6f).D(Dorsal.Small).Col("#5A6A8A", "#FF4E2E", "#2EE6FF", "#C9D3E0", "#FF3AA2").P(Pattern.Speckle, 0.4f).F(Feat.Teeth | Feat.Glow)
                .E(0.8f).B(Behave.Lazy, 0.5f).Pr(25000);

            // ================================================================ POND (added later: always append, ids are saved)
            N("Comet Goldfish", "Carassius auratus 'Comet'", Fr, C, Nm, "A goldfish with a racing tail. Does laps of the pond all day and judges the slow ones.")
                .Shape(Body.Fish, 0.14f, 0.34f, 0.22f, 0.45f, 0.6f).T(Tail.Fork, 1.8f).D(Dorsal.Small, 1.1f).Col("#FF6A1A", "#FFFFFF", "#FF3A0A", "#FFD0A0", "#FF8A3A").P(Pattern.Patches, 0.7f)
                .B(Behave.Normal, 1.3f).Pr(14);
            N("Shubunkin", "Carassius auratus 'Shubunkin'", Fr, C, Nm, "A goldfish that fell into a paint box and decided it liked it.")
                .Shape(Body.Fish, 0.13f, 0.36f, 0.22f, 0.45f, 0.6f).T(Tail.Fork, 1.5f).Col("#9AB8E8", "#FF5A2A", "#1A1A2A", "#E0E8F8", "#B8C8E8").P(Pattern.Patches, 1.2f).B(Behave.Normal, 1.1f)
                .Pr(16);
            N("Golden Orfe", "Leuciscus idus", Fr, U, Nm, "Hangs around the surface in gangs, waiting for crumbs. The pond's welcoming committee.")
                .Shape(Body.Fish, 0.24f, 0.22f, 0.16f, 0.5f, 0.45f).T(Tail.Fork, 1f).Col("#FFB43A", "#FFD87A", "#E07A1A", "#FFF0C8", "#FFC860").P(Pattern.Gradient).B(Behave.Surface, 1.2f).Pr(40);
            N("Sterlet", "Acipenser ruthenus", Fr, U, Nm, "A pocket-sized sturgeon. Bony plates, pointy nose, 200 million years of 'I was here first'.")
                .Shape(Body.Shark, 0.3f, 0.18f, 0.16f, 0.5f, 0.3f).T(Tail.Shark, 1f).D(Dorsal.Small, 0.8f).Col("#6A7280", "#C8CCD0", "#3A4048", "#E8E8E8", "#5A6270").P(Pattern.Plain)
                .F(Feat.Whiskers | Feat.Spikes).B(Behave.Bottom, 0.9f).Pr(60);
            N("Butterfly Koi", "Cyprinus rubrofuscus 'Hirenaga'", Fr, R, Nm, "A koi in a ball gown. Its fins trail behind it like a wedding dress.")
                .Shape(Body.Fish, 0.32f, 0.27f, 0.21f, 0.45f, 0.6f).T(Tail.Veil, 1.8f).D(Dorsal.Long, 0.8f, 1.8f).Col("#F4F0E6", "#1E1E1E", "#F2A21F", "#FFFFFF").P(Pattern.Patches, 1.2f)
                .F(Feat.Whiskers).B(Behave.Lazy, 0.8f).Pr(380);
            N("Lawn Gnomefish", "Gnomus hortensis", Fr, E, Ab, "Wears a pointy red hat. Nobody has ever seen it move. It is always somewhere else when you look back.")
                .Shape(Body.Round, 0.12f, 0.5f, 0.36f, 0.5f, 0.7f).T(Tail.Round, 0.8f).D(Dorsal.None).Col("#3A6AD0", "#F4F0E6", "#D82A2A", "#FFE0C8", "#3A6AD0").P(Pattern.Plain)
                .F(Feat.PartyHat | Feat.Mustache).E(1.2f).B(Behave.Still, 0.3f).Pr(1400);

            // ================================================================ LAND (terrariums; keep last, new ones go to the end of
            // CritterDB)
            CritterDB.AddAll();
            Breeding.AddAll();
            CritterDB.AddMixed();
        }

        /// <summary>Fish that live in garden ponds (pond jobs roll from these).</summary>
        static readonly string[] PondNames = { "Goldfish", "Comet Goldfish", "Shubunkin", "Golden Orfe", "Sterlet", "Koi", "Butterfly Koi", "Lawn Gnomefish", "Bone Koi" };
        static readonly float[] PondWeights = { 7f, 10f, 8f, 4f, 1.6f, 2f, 0.8f, 0.1f, 0.05f };

        /// <summary>A pond fish; rarityBoost makes koi more likely, the gnomefish / bone koi need weird / horror.</summary>
        public static FishSpecies RollPond(System.Random rng, float rarityBoost, bool allowWeird, bool allowHorror)
        {
            float total = 0;
            var w = new float[PondNames.Length];
            for (int i = 0; i < PondNames.Length; i++)
            {
                var s = ByName(PondNames[i]);
                if (s == null || (s.cat == FishCat.Horror && !allowHorror) || (s.cat == FishCat.Absurd && !allowWeird && rarityBoost < 1.5f)) continue;
                w[i] = PondWeights[i] * (s.rarity >= Rarity.Rare ? 1f + rarityBoost * 1.5f : 1f);
                total += w[i];
            }
            float r = (float)rng.NextDouble() * total;
            for (int i = 0; i < PondNames.Length; i++)
            {
                if (w[i] <= 0) continue;
                r -= w[i];
                if (r <= 0) return ByName(PondNames[i]);
            }
            return ByName("Comet Goldfish") ?? All[0];
        }

        // ------------------------------------------------------------------ queries
        public static List<FishSpecies> Pool(Water w, int maxRarity, FishCat? cat = null, bool includeWeird = true)
        {
            var list = new List<FishSpecies>();
            foreach (var s in All)
            {
                if (s.name == "Leviathan Guppy" || s.bred) continue;
                if (s.water != w) continue;
                if ((int)s.rarity > maxRarity) continue;
                if (cat.HasValue && s.cat != cat.Value) continue;
                if (!includeWeird && s.cat != FishCat.Normal) continue;
                list.Add(s);
            }
            return list;
        }

        public static FishSpecies ByName(string n)
        {
            foreach (var s in All) if (s.name == n) return s;
            return null;
        }

        /// <summary>Weighted random species of a given water type. rarityBoost shifts odds toward rarer fish.</summary>
        public static FishSpecies Roll(System.Random rng, Water w, float rarityBoost, bool allowHorror, bool allowWeird)
        {
            float total = 0;
            var pool = new List<(FishSpecies, float)>();
            foreach (var s in All)
            {
                if (s.water != w || s.name == "Leviathan Guppy" || s.bred) continue;
                if (!allowHorror && s.cat == FishCat.Horror) continue;
                if (!allowWeird && (s.cat == FishCat.Absurd || s.cat == FishCat.Goofy)) continue;
                float wgt;
                switch (s.rarity)
                {
                    case Rarity.Common: wgt = 10f; break;
                    case Rarity.Uncommon: wgt = 4.5f + rarityBoost * 2f; break;
                    case Rarity.Rare: wgt = 0.9f + rarityBoost * 2.2f; break;
                    case Rarity.Epic: wgt = 0.12f + rarityBoost * 0.9f; break;
                    default: wgt = 0.015f + rarityBoost * 0.25f; break;
                }
                if (s.cat != FishCat.Normal) wgt *= 0.6f;
                pool.Add((s, wgt));
                total += wgt;
            }
            float r = (float)rng.NextDouble() * total;
            foreach (var p in pool)
            {
                r -= p.Item2;
                if (r <= 0) return p.Item1;
            }
            return pool.Count > 0 ? pool[pool.Count - 1].Item1 : All[0];
        }
    }
}

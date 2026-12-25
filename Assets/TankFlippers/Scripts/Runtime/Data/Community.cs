using System.Collections.Generic;

namespace TF
{
    /// <summary>Who gets along with whom in a vivarium (docs/VIVARIUMS.md): nobody is ever eaten here, but an animal with the wrong
    /// neighbours sulks, goes pale and won't sell. Only a tank with a pool is a community; plain terrariums don't ask.</summary>
    public static class Community
    {
        public enum Clash : byte { None, Dinner, Toxic, Loner, Water }

        // model -> longest land animal and longest fish it would eat (metres), poisonous skin, amphibian, wants to be the only one of its
        // kind
        static readonly Dictionary<string, (float land, float fish, bool toxic, bool amph, bool loner)> manners = new Dictionary<string, (float, float, bool, bool, bool)>
        {
            { "FireBellyNewt", (0, 0, true, true, false) }, { "FireBelliedToad", (0, 0, true, true, false) }, { "FireSalamander", (0, 0, true, true, false) },
            { "DartFrog", (0, 0, true, true, false) },
            { "RedEyedTreeFrog", (0, 0, false, true, false) }, { "WhitesTreeFrog", (0.06f, 0, false, true, false) }, { "PacmanFrog", (0.14f, 0.12f, false, true, true) },
            { "FrogPrince", (0, 0, false, true, false) }, { "LifeguardFrog", (0, 0, false, true, false) }, { "VikingDragon", (0.1f, 0, false, false, true) },
            { "Mudskipper", (0.05f, 0.05f, false, false, false) }, { "WaterDragon", (0.16f, 0.05f, false, false, true) }, { "GreenBasilisk", (0.14f, 0.04f, false, false, false) },
            { "DwarfCaiman", (0.4f, 0.3f, false, false, true) }, { "HandbagCaiman", (0.4f, 0.3f, false, false, true) },
            { "EmeraldTreeBoa", (0.25f, 0, false, false, true) }, { "PaintedTurtle", (0.09f, 0.048f, false, false, false) }, { "MapTurtle", (0.09f, 0.048f, false, false, false) },
            { "MuskTurtle", (0.06f, 0.046f, false, false, false) },
            { "GreenTreePython", (0.25f, 0, false, false, true) }, { "BallPython", (0.25f, 0, false, false, true) }, { "CornSnake", (0.25f, 0, false, false, false) },
            { "HognoseSnake", (0.16f, 0, false, false, false) }, { "BaguettePython", (0, 0, false, false, false) },
            { "TokayGecko", (0.13f, 0, false, false, true) }, { "LeopardGecko", (0.06f, 0, false, false, false) }, { "BeardedDragon", (0.1f, 0, false, false, true) },
            { "FrilledDragon", (0.11f, 0, false, false, false) }, { "BlueTongueSkink", (0.1f, 0, false, false, true) },
            { "VeiledChameleon", (0.07f, 0, false, false, true) }, { "PantherChameleon", (0.07f, 0, false, false, true) }, { "DiscoChameleon", (0.07f, 0, false, false, false) },
            { "RedkneeTarantula", (0.09f, 0, false, false, true) }, { "EmperorScorpion", (0.09f, 0, false, false, false) },
            { "OrchidMantis", (0.04f, 0, false, false, true) }, { "TinyTRex", (0.5f, 0.3f, false, false, true) },
        };

        internal static void Manners(Critter c)
        {
            if (manners.TryGetValue(c.model, out var m))
            {
                c.bite = m.land;
                c.fishBite = m.fish;
                c.toxic = m.toxic;
                c.amph = m.amph;
                c.loner = m.loner;
            }
        }

        /// <summary>The same animal in another coat counts as the same.</summary>
        static bool Same(FishSpecies a, FishSpecies b) => a == b || a.critter != null && b.critter != null && a.critter.model == b.critter.model || a.blend != null && a.blend == b.blend;

        /// <summary>What `a` has against sharing a tank with `b` (`a` is the one that suffers).</summary>
        public static Clash Between(FishSpecies a, FishSpecies b)
        {
            var c = a.critter;
            var d = b.critter;
            if (Same(a, b)) return c != null && c.loner ? Clash.Loner : Clash.None;
            // one look at the belly and nobody is hungry any more
            if (d != null && a.length <= (c != null ? d.bite : d.fishBite) && !(c != null && c.toxic)) return Clash.Dinner;
            if (c != null && d != null && c.amph && d.toxic) return Clash.Toxic;
            return Clash.None;
        }

        static readonly List<FishSpecies> kinds = new List<FishSpecies>();

        /// <summary>The first thing wrong between the animals of a tank: who suffers and from whom.</summary>
        public static Clash Check(List<FishSpecies> all, out FishSpecies who, out FishSpecies with)
        {
            for (int i = 0; i < all.Count; i++) for (int j = 0; j < all.Count; j++)
                if (i != j)
                {
                    var k = Between(all[i], all[j]);
                    if (k != Clash.None)
                    {
                        who = all[i];
                        with = all[j];
                        return k;
                    }
                }
            who = with = null;
            return Clash.None;
        }

        public static string Say(Clash k, FishSpecies who, FishSpecies with)
        {
            switch (k)
            {
                case Clash.Dinner: return "The " + with.name + " looks at the " + who.name + " like a menu.";
                case Clash.Toxic: return "The skin of the " + with.name + " is poison for the " + who.name + ".";
                case Clash.Loner: return "A " + who.name + " wants to be the only one of its kind.";
                case Clash.Water: return "The " + who.name + " needs a " + (who.critter != null ? who.critter.PoolName : who.WaterName.ToLowerInvariant() + " pool") + ".";
            }
            return "";
        }

        /// <summary>In a few words, for the tank card: "all friends", "3 kinds, all friends"...</summary>
        public static int Kinds(List<FishSpecies> all, out bool pool, out bool land)
        {
            kinds.Clear();
            pool = land = false;
            foreach (var s in all)
            {
                if (s.critter == null) pool = true; else land = true;
                if (!kinds.Exists(x => Same(x, s))) kinds.Add(s);
            }
            return kinds.Count;
        }

        /// <summary>Animals of at least three kinds, fish in the pool and somebody on land: a whole little world.</summary>
        public const int Full = 3;
    }
}

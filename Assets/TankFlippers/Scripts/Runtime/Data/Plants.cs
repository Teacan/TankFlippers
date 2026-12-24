using System.Text;

namespace TF
{
    /// <summary>What a live plant does for the tank it grows in.</summary>
    public enum PlantFx : byte
    {
        None, LessAlgae, MoreAir, ClearWater, Healing, SellsMore, Popular, CleanGravel, Glow, Mystery, Fake, Damp, Count
    }

    /// <summary>
    /// Plant effects. Every intact plant placed in a tank counts; two of a kind help more than one, after that it
    /// barely adds up. Server uses them for the shop day (algae, gravel, cloudiness, sales) and the live tick (air,
    /// healing, cloudiness); every peer uses them for the tank card and the glowing coral.
    /// </summary>
    public static class Plants
    {
        public static PlantFx Fx(PM m)
        {
            switch (m)
            {
                case PM.Anubias: case PM.MossBall: return PlantFx.LessAlgae;
                case PM.AmazonSword: case PM.Kelp: return PlantFx.MoreAir;
                case PM.Vallisneria: case PM.SeaFan: return PlantFx.ClearWater;
                case PM.JavaFern: case PM.Staghorn: return PlantFx.Healing;
                case PM.RedLudwigia: case PM.Anemone: return PlantFx.SellsMore;
                case PM.BrainCoral: return PlantFx.Popular;
                case PM.CarpetGrass: return PlantFx.CleanGravel;
                case PM.MushroomCoral: return PlantFx.Glow;
                case PM.CactusPlant: return PlantFx.Mystery;
                case PM.PlasticPlant: return PlantFx.Fake;
                // terrariums
                case PM.TFern: case PM.TMoss: return PlantFx.Damp;
                case PM.TPothos: case PM.TAirPlant: return PlantFx.LessAlgae;
                case PM.TAloe: case PM.TSnakePlant: return PlantFx.Healing;
                case PM.TBromeliad: case PM.TJade: case PM.TBarrelCactus: return PlantFx.Popular;
                case PM.TMonstera: case PM.TOrchid: case PM.TPricklyPear: return PlantFx.SellsMore;
                case PM.TPitcher: case PM.TFlytrap: case PM.TSavannaGrass: return PlantFx.CleanGravel;
                // aquascapes
                case PM.S_Anubias: case PM.S_Buce: case PM.S_Frogbit: case PM.S_MJava: case PM.S_MPellia: case PM.S_MSpiky:
                    return PlantFx.LessAlgae;
                case PM.S_Hygro: case PM.S_Feather: case PM.S_MRiccia: case PM.S_MFlame: case PM.S_Lily: return PlantFx.MoreAir;
                case PM.S_Vallis: case PM.S_GrassBush: case PM.S_MWeeping: case PM.S_MChristmas: case PM.S_MMiniChristmas:
                    return PlantFx.ClearWater;
                case PM.S_JavaFern: case PM.S_Bolbitis: case PM.S_MFissidens: return PlantFx.Healing;
                case PM.S_Rotala: case PM.S_MRiccardia: case PM.S_MPeacock: return PlantFx.SellsMore;
                case PM.S_Carpet: case PM.S_Grass: case PM.S_MStar: return PlantFx.CleanGravel;
                // vivariums
                case PM.S_PondLily: case PM.S_OrchidBranch: case PM.S_JungleMix: return PlantFx.SellsMore;
                case PM.S_Cattail: case PM.S_Papyrus: case PM.S_WaterLettuce: return PlantFx.ClearWater;
                case PM.S_Taro: case PM.S_Bromeliad: case PM.S_Duckweed: return PlantFx.Damp;
                case PM.S_Monstera: case PM.S_GiantPad: return PlantFx.Popular;
                case PM.S_PeaceLily: return PlantFx.Healing;
                case PM.S_Pothos: return PlantFx.LessAlgae;
                default: return PlantFx.None;
            }
        }

        public static string Short(PlantFx f, bool land = false)
        {
            if (land && f == PlantFx.LessAlgae) return "cleaner glass";
            switch (f)
            {
                case PlantFx.LessAlgae: return "less algae";
                case PlantFx.MoreAir: return "more air";
                case PlantFx.ClearWater: return "clearer water";
                case PlantFx.Healing: return "healing";
                case PlantFx.SellsMore: return "sells higher";
                case PlantFx.Popular: return "more buyers";
                case PlantFx.CleanGravel: return "cleaner floor";
                case PlantFx.Glow: return "glows";
                case PlantFx.Mystery: return "???";
                case PlantFx.Fake: return "fake (fish can tell)";
                case PlantFx.Damp: return "holds the damp";
                default: return "";
            }
        }

        /// <summary>The AquaMart line under a plant.</summary>
        public static string Desc(PlantFx f, bool land = false)
        {
            if (land) switch (f)
            {
                case PlantFx.LessAlgae: return "Drinks up the splashes: the glass gets grimy slower.";
                case PlantFx.Healing: return "Poorly animals recover much faster.";
                case PlantFx.SellsMore: return "Everybody looks their best on it: animals sell for more.";
                case PlantFx.Popular: return "Customers stop and stare: animals sell more often.";
                case PlantFx.CleanGravel: return "Eats flies or holds the soil: the floor gets dirty slower.";
                case PlantFx.Damp: return "Holds the damp: the humidity drops much slower.";
            }
            switch (f)
            {
                case PlantFx.LessAlgae: return "Algae grows a lot slower on the glass.";
                case PlantFx.MoreAir: return "Makes oxygen: the air lasts much longer without a pump.";
                case PlantFx.ClearWater: return "Filters the water: cloudiness clears by itself.";
                case PlantFx.Healing: return "Sick fish recover much faster.";
                case PlantFx.SellsMore: return "Fish look their best: they sell for more.";
                case PlantFx.Popular: return "Customers stop and stare: fish sell more often.";
                case PlantFx.CleanGravel: return "Holds the gravel together: it gets dirty slower.";
                case PlantFx.Glow: return "Glows softly: the tank stays lit without an LED.";
                case PlantFx.Mystery: return "Does something different every day. Nobody knows why.";
                case PlantFx.Fake: return "Does nothing. Customers notice: fish sell a bit less often.";
                default: return "";
            }
        }

        /// <summary>The effect a cactus has today (the same on every peer).</summary>
        public static PlantFx MysteryToday(int tankId) => (PlantFx)(1 + (Meta.I.day * 7 + tankId * 3) % 7);

        /// <summary>Counts of each effect among intact plants placed in this tank.</summary>
        public static int[] In(World w, int tankId)
        {
            var n = new int[(int)PlantFx.Count];
            if (w == null) return n;
            foreach (var p in w.props.Values)
            {
                if (p.tank != tankId || p.slot >= 0 || p.broken || p.def == null || p.def.cat != ItemCat.Plant || p.holder != World.NoOne)
                    continue;
                var f = Fx(p.def.model);
                if (f == PlantFx.Mystery) { n[(int)PlantFx.Mystery]++; f = MysteryToday(tankId); }
                n[(int)f]++;
            }
            return n;
        }

        /// <summary>1 for one plant of a kind, 1.6 for two, 1.9 for three or more: diminishing.</summary>
        public static float Stack(int count) => count <= 0 ? 0 : count == 1 ? 1f : count == 2 ? 1.6f : 1.9f;

        /// <summary>"less algae · more air" for the tank card (empty if there are no effects); at most `max` of them, then "+2".</summary>
        public static string Summary(int[] n, bool land = false, int max = 99)
        {
            var sb = new StringBuilder();
            int shown = 0, more = 0;
            for (int i = 1; i < n.Length; i++)
            {
                if (n[i] <= 0 || (PlantFx)i == PlantFx.Mystery) continue;
                if (shown >= max) { more++; continue; }
                if (shown++ > 0) sb.Append(" · ");
                sb.Append(Short((PlantFx)i, land));
            }
            if (more > 0) sb.Append(" · +").Append(more);
            return sb.ToString();
        }
    }
}

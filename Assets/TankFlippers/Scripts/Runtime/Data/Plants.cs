using System.Text;
using UnityEngine;

namespace TF
{
    /// <summary>What a live plant does for the tank it grows in.</summary>
    public enum PlantFx : byte { None, LessAlgae, MoreAir, ClearWater, Healing, SellsMore, Popular, CleanGravel, Glow, Mystery, Fake, Count }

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
                default: return PlantFx.None;
            }
        }

        public static string Short(PlantFx f)
        {
            switch (f)
            {
                case PlantFx.LessAlgae: return "less algae";
                case PlantFx.MoreAir: return "more air";
                case PlantFx.ClearWater: return "clearer water";
                case PlantFx.Healing: return "healing";
                case PlantFx.SellsMore: return "fish sell higher";
                case PlantFx.Popular: return "more buyers";
                case PlantFx.CleanGravel: return "cleaner gravel";
                case PlantFx.Glow: return "glows";
                case PlantFx.Mystery: return "???";
                case PlantFx.Fake: return "fake (fish can tell)";
                default: return "";
            }
        }

        /// <summary>The AquaMart line under a plant.</summary>
        public static string Desc(PlantFx f)
        {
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
                if (p.tank != tankId || p.slot >= 0 || p.broken || p.def == null || p.def.cat != ItemCat.Plant || p.holder != World.NoOne) continue;
                var f = Fx(p.def.model);
                if (f == PlantFx.Mystery) { n[(int)PlantFx.Mystery]++; f = MysteryToday(tankId); }
                n[(int)f]++;
            }
            return n;
        }

        /// <summary>1 for one plant of a kind, 1.6 for two, 1.9 for three or more: diminishing.</summary>
        public static float Stack(int count) => count <= 0 ? 0 : count == 1 ? 1f : count == 2 ? 1.6f : 1.9f;

        /// <summary>"less algae · more air" for the tank card (empty if there are no effects).</summary>
        public static string Summary(int[] n)
        {
            var sb = new StringBuilder();
            for (int i = 1; i < n.Length; i++)
            {
                if (n[i] <= 0 || (PlantFx)i == PlantFx.Mystery) continue;
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(Short((PlantFx)i));
            }
            return sb.ToString();
        }
    }
}

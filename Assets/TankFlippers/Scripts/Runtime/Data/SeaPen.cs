using UnityEngine;

namespace TF
{
    /// <summary>The pens of the Reef Nursery: six basins that stand in the sea at Coral Cove (Nursery.cs builds the place). A pen is a big
    /// salt water tank the tide looks after: always full, always clear, no gear, and nobody buys out of it. What it is for is
    /// families (<see cref="Breeding"/>): couples need no plant in there and feel more at home than in the shop.</summary>
    public static class SeaPen
    {
        public const int Count = 6, Frame = 8, Cap = 40;
        const int Seed = 900;

        /// <summary>The glass box: long, wide and only chest-deep.</summary>
        public static readonly Vector3 Size = new Vector3(4f, 1.1f, 2.4f);

        // (what the next one costs, and from which level it is for rent)
        static readonly int[] price = { 180, 450, 900, 1600, 2500, 3600 }, level = { 3, 4, 6, 8, 10, 12 };

        public static TankSpec Spec(int n) => new TankSpec { size = Size, frame = Frame, stand = 0, water = Water.Salt,
            substrate = FloorArt.Sand, seed = Seed + n };

        /// <summary>Out here they grow: small ones to more than twice their size in a shop tank, big ones only a little.</summary>
        public static float Grown(FishSpecies s) => Mathf.Lerp(2.3f, 1.3f, Mathf.InverseLerp(0.05f, 0.35f, s.length));

        /// <summary>Which pen this is (-1: none at all).</summary>
        public static int Of(TankSpec s) => s != null && s.Pen ? Mathf.Clamp(s.seed - Seed, 0, Count - 1) : -1;

        public static string Name(int n) => "Sea pen " + (n + 1);

        public static bool Has(Meta m, int n) => m != null && (m.pens & 1 << n) != 0;

        public static int Owned(Meta m)
        {
            int k = 0;
            for (int i = 0; i < Count; i++) if (Has(m, i)) k++;
            return k;
        }

        public static int Price(Meta m) => m.Price(price[Mathf.Min(Owned(m), Count - 1)]);
        public static int Level(Meta m) => level[Mathf.Min(Owned(m), Count - 1)];
        public static int FirstLevel => level[0];

        // ------------------------------------------------------------------ what Sea Life Bay pays for young animals
        static int wishDay = -1;
        static FishSpecies wish;

        /// <summary>The species Sea Life Bay is looking for today (everybody works it out alike).</summary>
        public static FishSpecies Wanted(int day)
        {
            if (day == wishDay && wish != null) return wish;
            wishDay = day;
            var r = new System.Random(day * 7919 + 13);
            FishSpecies best = null;
            for (int i = 0; i < 400; i++)
            {
                var s = FishDB.Get(r.Next(FishDB.Count));
                if (s.water != Water.Salt || s.critter != null || s.Root != s || s.rarity > Rarity.Rare || Breeding.Hybrid(s)) continue;
                best = s;
                break;
            }
            return wish = best;
        }

        /// <summary>For one of them. Animals that were born here are worth more than they cost in a shop; for any other it is what the
        /// bin pays.</summary>
        public static int Worth(FishSpecies s, bool bred, bool young, int day)
        {
            float k = young ? 0.15f : !bred ? 0.5f : s.Root == Wanted(day) ? 1.7f : 1.15f;
            return Mathf.Max(young ? 1 : 3, Mathf.RoundToInt(s.price * k));
        }
    }
}

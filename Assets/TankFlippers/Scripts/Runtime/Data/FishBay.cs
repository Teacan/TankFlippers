using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum BayCond : byte { New, UsedWorks, Filthy, ForParts, Mystery, PartsLot }

    /// <summary>FishBay: a second-hand marketplace on the phone. New listings every morning, generated from the day
    /// number (same on every peer). Used gear is cheap and can be above your level; broken gear is nearly free
    /// (repair it at the bench); sellers under 2.5 stars sometimes ship something broken anyway.</summary>
    public static class FishBay
    {
        public struct Listing
        {
            public int item;          // ItemDB id (Mystery: the hidden prize; PartsLot: spare parts kit)
            public BayCond cond;
            public int price;
            public string title, seller;
            public float rating;      // 1..5 stars
            public bool scam;         // decided now, revealed on delivery
            public int dirt;          // 0..255 when it arrives
        }

        public const int PerDay = 7;
        static int cacheDay = -999;
        static List<Listing> cache;

        static readonly string[] Sellers =
        {
            "reefmaster69", "GrandmaGuppy", "xX_FishLord_Xx", "TankYouVeryMuch", "bubbles_n_troubles", "SnailMailSam",
            "CichlidCindy", "KoiBoi", "AquaDad_2001", "planted_pete", "ShrimpLord", "the_net_guy", "DiscusDave",
            "BettaThanYou", "filter_freak", "MossyMargaret", "deal_or_eel", "CaptainCanister", "plecoplease", "SaltySue"
        };

        public static List<Listing> Today(int day)
        {
            if (day == cacheDay && cache != null) return cache;
            var rng = new System.Random(day * 7919 + 113);
            var list = new List<Listing>();
            var gear = new List<ItemDef>();
            var decor = new List<ItemDef>();
            foreach (var d in ItemDB.All)
            {
                if (d.hidden) continue;
                if (d.cat == ItemCat.Equipment) gear.Add(d);
                else if (d.cat == ItemCat.Decor && d.price >= 30) decor.Add(d);
            }
            for (int i = 0; i < PerDay; i++)
            {
                var l = new Listing
                    { seller = Sellers[rng.Next(Sellers.Length)], rating = Mathf.Round((1.5f + (float)rng.NextDouble() * 3.5f) * 2f) / 2f };
                if (i == PerDay - 1)
                {
                    // a special: a mystery box or a lot of spare parts
                    if (rng.NextDouble() < 0.5)
                    {
                        var prize = decor[rng.Next(decor.Count)];
                        l.cond = BayCond.Mystery;
                        l.item = prize.id;
                        l.price = 25 + rng.Next(0, 3) * 5;
                        l.title = Pick(rng, "MYSTERY BOX!! could be anything", "Mystery aquarium box (no peeking)",
                            "Box of tank stuff from the attic", "??? MYSTERY ??? good stuff inside");
                    }
                    else
                    {
                        l.cond = BayCond.PartsLot;
                        l.item = ItemDB.SpareParts;
                        l.price = 38 + rng.Next(0, 3) * 4;
                        l.title = Pick(rng, "Lot of 3 spare parts kits", "3x repair kit, bought too many", "Spare parts bundle (3 kits)");
                    }
                }
                else
                {
                    var d = i == PerDay - 2 ? decor[rng.Next(decor.Count)] : gear[rng.Next(gear.Count)];
                    l.item = d.id;
                    double r = rng.NextDouble();
                    l.cond = r < 0.2 ? BayCond.New : r < 0.52 ? BayCond.UsedWorks : r < 0.78 ? BayCond.Filthy : BayCond.ForParts;
                    if (d.cat == ItemCat.Decor && l.cond == BayCond.ForParts) l.cond = BayCond.Filthy;
                    float mul = l.cond == BayCond.New ? 0.85f + (float)rng.NextDouble() * 0.15f
                        : l.cond == BayCond.UsedWorks ? 0.45f + (float)rng.NextDouble() * 0.2f
                        : l.cond == BayCond.Filthy ? 0.25f + (float)rng.NextDouble() * 0.15f
                        : 0.07f + (float)rng.NextDouble() * 0.08f;
                    l.price = Mathf.Max(3, Mathf.RoundToInt(d.price * mul));
                    l.dirt = l.cond == BayCond.New ? 0 : l.cond == BayCond.UsedWorks ? 40 : l.cond == BayCond.Filthy ? 220 : 120;
                    l.title = Title(rng, d.name, l.cond);
                }
                l.scam = l.rating < 2.5f && l.cond != BayCond.ForParts && l.cond != BayCond.PartsLot && rng.NextDouble() < 0.4;
                list.Add(l);
            }
            cacheDay = day;
            cache = list;
            return list;
        }

        static string Pick(System.Random r, params string[] s) => s[r.Next(s.Length)];

        static string Title(System.Random r, string n, BayCond c)
        {
            switch (c)
            {
                case BayCond.New:
                    return Pick(r, n + " NEW IN BOX", "Brand new " + n + ", wrong size for me", n + " - still sealed!",
                        "Unwanted gift: " + n);
                case BayCond.UsedWorks:
                    return Pick(r, n + ", works great", n + " (used, works)", "Moving sale: " + n, n + " - lightly used",
                        n + " L@@K barely used");
                case BayCond.Filthy:
                    return Pick(r, n + ", needs a clean", n + " from my uncle's garage", n + " - smells a bit", "dusty " + n + ", works?",
                        n + " (it's fine, just gross)");
                default:
                    return Pick(r, n + " FOR PARTS", n + ", broken, makes a noise", n + " - won't turn on", n + " as-is, no returns",
                        "dead " + n + ", maybe fixable");
            }
        }

        public static string CondName(BayCond c) => c == BayCond.New ? "New in box"
            : c == BayCond.UsedWorks ? "Used · works"
            : c == BayCond.Filthy ? "Used · filthy"
            : c == BayCond.ForParts ? "For parts · broken"
            : c == BayCond.Mystery ? "Mystery"
            : "Bundle";

        public static string CondCol(BayCond c) => c == BayCond.New ? "1f9a5a"
            : c == BayCond.UsedWorks ? "1e7fd8"
            : c == BayCond.Filthy ? "b07a20"
            : c == BayCond.ForParts ? "d04030"
            : "9a5aff";

        public static bool Bought(Meta m, int i) => m.bayDay == m.day && (m.bayBought & (1 << i)) != 0;
    }
}

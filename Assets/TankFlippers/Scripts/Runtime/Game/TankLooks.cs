using System.Collections.Generic;
using B = TF.BackArt;
using F = TF.FloorArt;

namespace TF
{
    /// <summary>What stands behind and lies at the bottom of the tanks of every job location. Several pairs = the client redecorates
    /// now and then (picked by the tank's seed, the same on every peer). The ocean park sets its own in Park.cs.</summary>
    public static partial class Locations
    {
        // location -> one row per tank slot: backdrop, floor, backdrop, floor, ...
        static readonly Dictionary<int, int[][]> TankLooks = new Dictionary<int, int[][]>
        {
            // Edna: posters, grandma's marbles
            [1] = new[] { new[] { B.Ocean, F.Marbles, B.Jungle, F.Mix, B.Ocean, F.Cobbles } },
            // Kevin's dorm
            [2] = new[] { new[] { B.Space, F.Neon, B.Space, F.Black, B.Midnight, F.Neon } },
            // the dentist: calm down, everybody
            [3] = new[] { new[] { B.Slate, F.Zen, B.Moss, F.White, B.Plants, F.Slate } },
            [4] = new[] { new[] { B.Roots, F.Litter, B.Branches, F.Bark, B.Rocks, F.Cobbles },
                new[] { B.Plants, F.Sand, B.Jungle, F.Marbles, B.Grass, F.Clover } },
            [5] = new[] { new[] { B.Bamboo, F.Zen, B.Basalt, F.Zen } },                                                         // Sushi Zen
            // old money
            [6] = new[] { new[] { B.Temple, F.Tiles, B.Waterfall, F.Tiles }, new[] { B.Midnight, F.Gold, B.Plants, F.Gold } },
            // Dr. Kraken
            [7] = new[] { new[] { B.Lava, F.Lava, B.Ice, F.Glacier }, new[] { B.Midnight, F.Neon } },
            // breeding tanks: bare glass, marbles so no egg gets eaten
            [8] = new[] { new[] { B.None, F.Marbles }, new[] { B.None, F.Soil }, new[] { B.None, F.Marbles } },
            // the city aquarium
            [9] = new[] { new[] { B.Reef, F.Coral }, new[] { B.Kelp, F.Shells } },
            // the lighthouse
            [10] = new[] { new[] { B.Wreck, F.Planks, B.Wreck, F.Shells } },
            // Splashtopia: lost city, found treasure
            [11] = new[] { new[] { B.Temple, F.Gold } },
            [16] = new[] { new[] { B.Waterfall, F.Cobbles }, new[] { B.None, F.Zen }, new[] { B.Plants, F.Moss, B.Slate, F.Moss } },
            [17] = new[] { new[] { B.Forest, F.Litter }, new[] { B.Rocks, F.Sand }, new[] { B.None, F.Clover },
                new[] { B.Moss, F.Bark, B.Mangrove, F.Litter } }, // flooded forest, Lake Malawi, the column, the frogs' corner
        };

        static void DressTanks(int loc, LocInfo info)
        {
            if (loc == 15) loc = 6; // the villa by night
            if (!TankLooks.TryGetValue(loc, out var rows)) return;
            for (int i = 0; i < info.tankSlots.Count && i < rows.Length; i++)
            {
                var s = info.tankSlots[i].spec;
                int n = rows[i].Length / 2, k = (int)((uint)(s.seed / 7) % (uint)n) * 2;
                s.background = rows[i][k];
                s.substrate = rows[i][k + 1];
            }
        }
    }
}

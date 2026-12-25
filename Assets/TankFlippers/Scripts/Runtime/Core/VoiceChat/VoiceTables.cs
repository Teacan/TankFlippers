using System;

namespace TF
{
    /// <summary>How likely every number of the voice codec is, measured on speech. Both sides must have exactly the same tables:
    /// whole numbers only, learnt from speech by `Tools/voice/learn.py`.</summary>
    public static class VoiceTables
    {
        public const int OddsBits = 14, Kinds = 11, Contexts = 5, Escape = 15, Jump = 7;
        /// <summary>[how finely the band is rounded][how loud the two tones before were] = the odds of 0..15, added up.</summary>
        public static readonly int[][][] Mag = new int[Kinds][][];
        /// <summary>[first block of a packet, second block] = the odds that a band is -7..7 steps louder than guessed.</summary>
        public static readonly int[][] Loud = new int[2][];
#if VOICE_TRAIN
        public static Action<int[], int> Count;
#endif

        public static int Ctx(int p1, int p2)
        {
            int s = p1 * 2 + p2;
            return s == 0 ? 0 : s <= 2 ? 1 : s <= 5 ? 2 : s <= 11 ? 3 : 4;
        }

        /// <summary>For every kind of band and every context: how often a 0 comes (of 16384), and what share is left from each number to
        /// the next (of 1024).</summary>
        static readonly int[,,] Learnt =
        {
            { { 8191, 204 }, { 8191, 204 }, { 8191, 204 }, { 8191, 204 }, { 8191, 204 } },
            { { 14247, 20 }, { 12725, 20 }, { 11329, 20 }, { 14149, 511 }, { 8191, 204 } },
            { { 12198, 45 }, { 9910, 38 }, { 9143, 41 }, { 8436, 147 }, { 8191, 204 } },
            { { 10796, 137 }, { 7529, 97 }, { 7098, 106 }, { 5983, 263 }, { 6143, 341 } },
            { { 9769, 293 }, { 6133, 249 }, { 5675, 252 }, { 4705, 364 }, { 4997, 410 } },
            { { 9988, 431 }, { 5797, 386 }, { 4651, 422 }, { 3653, 490 }, { 3116, 570 } },
            { { 6828, 568 }, { 5304, 503 }, { 4021, 550 }, { 3094, 593 }, { 2779, 614 } },
            { { 4692, 669 }, { 4522, 637 }, { 3306, 664 }, { 2481, 693 }, { 2337, 694 } },
            { { 2128, 814 }, { 2947, 782 }, { 2463, 777 }, { 2411, 776 }, { 2477, 746 } },
            { { 1704, 862 }, { 2745, 827 }, { 2241, 835 }, { 1638, 848 }, { 1478, 830 } },
            { { 1250, 909 }, { 1834, 906 }, { 1662, 915 }, { 1179, 921 }, { 1137, 889 } },
        };

        static VoiceTables()
        {
            for (int k = 0; k < Kinds; k++)
            {
                Mag[k] = new int[Contexts][];
                for (int c = 0; c < Contexts; c++) Mag[k][c] = Falling(Learnt[k, c, 0], Learnt[k, c, 1]);
            }
            Loud[0] = Sum(new[] { 710, 278, 448, 713, 850, 1111, 1350, 7708, 1046, 750, 502, 326, 170, 91, 331 });
            Loud[1] = Sum(new[] { 107, 92, 195, 361, 597, 1120, 1946, 8789, 1412, 716, 402, 268, 147, 96, 136 });
        }

        /// <summary>Odds that fall by the same share from number to number: `zero` of 16384 for the 0, then x `keep` / 1024 each.</summary>
        static int[] Falling(int zero, int keep)
        {
            const int All = 1 << OddsBits;
            var o = new int[Escape + 2];
            o[1] = zero;
            int left = All - zero;
            for (int s = 1; s < Escape; s++)
            {
                int take = Math.Max(1, left * (1024 - keep) / 1024);
                take = Math.Min(take, left - (Escape - s));
                o[s + 1] = o[s] + take;
                left -= take;
            }
            o[Escape + 1] = All;
            return o;
        }

        static int[] Sum(int[] odds)
        {
            var o = new int[odds.Length + 1];
            for (int i = 0; i < odds.Length; i++) o[i + 1] = o[i] + odds[i];
            o[odds.Length] = 1 << OddsBits;
            return o;
        }
    }
}

using System;
using UnityEngine;

namespace TF
{
    /// <summary>Career counters that the shop keeps (saved with the game, replicated with <see cref="Meta"/>).
    /// New ones go at the END: saves store them by position.</summary>
    public enum Stat : byte
    {
        Slaps, HighFives, Shoves, Litres, DecorPlaced, Spent, TanksSold, Getaways, PerfectJobs, Squashed, Netted, Earned, LandJobs, Mists,
        Scapes, PoolJobs, Worlds, Cured, Styled, Crises, Washes, Hatched, Brave, Count
    }

    /// <summary>Trophies: three tiers each (bronze, silver, gold), worked out from the shared <see cref="Meta"/>, so the
    /// whole crew earns them together and they come back with the save. Every peer toasts its own unlocks.</summary>
    public static class Trophies
    {
        public struct Def
        {
            public string name, desc, glyph, col, unit;
            public int[] tiers;
            public Func<Meta, int> value;
        }

        static int Debt(Meta m) => Mathf.Clamp(25000 - m.debt, 0, 25000);

        public static readonly Def[] All =
        {
            D("Busy Bee", "Finish jobs for clients.", "✓", "ff8a2a", m => m.jobsDone, 1, 10, 30),
            D("Perfectionist", "Finish jobs with five stars.", "✦", "ffc21f", m => m.Get(Stat.PerfectJobs), 1, 8, 25),
            D("Fish Medic", "Rescue clients' fish into the bucket.", "♥", "ff4f6a", m => m.fishSaved, 10, 60, 250),
            D("Fish Wrangler", "Catch fish with the net.", "◎", "1fc9bb", m => m.Get(Stat.Netted), 10, 100, 500),
            D("Collector", "Catch different species (Fishdex).", "✪", "8a4aff", m => m.DexCount(2), 5, 20, 50),
            D("Hose Hero", "Pour water into tanks.", "≋", "2ee6d6", m => m.Get(Stat.Litres), 200, 3000, 20000, " L"),
            D("Interior Designer", "Put decor and plants into tanks.", "✿", "6ad44a", m => m.Get(Stat.DecorPlaced), 5, 30, 120),
            D("Fishmonger", "Sell fish from your shop.", "$", "3cc85a", m => m.fishSold, 5, 40, 150),
            D("Flipper", "Sell display tanks.", "⚓", "3a9cff", m => m.Get(Stat.TanksSold), 1, 5, 15),
            D("Big Spender", "Spend money at AquaMart, FishMart and FishBay.", "♛", "f2b81f", m => m.Get(Stat.Spent), 1000, 10000, 50000, " $"),
            D("Debt Slayer", "Pay back AquaCorp.", "⚡", "d8364a", Debt, 2500, 12500, 25000, " $"),
            D("Moving Up", "Reach a higher level.", "★", "ffd23f", m => m.Level, 3, 6, 10),
            D("Old Faithful", "Keep the shop open for days.", "☀", "ffa84a", m => m.day, 7, 30, 100),
            D("Slap Happy", "Slap people with a fish.", "✋", "ffb020", m => m.Get(Stat.Slaps), 1, 20, 100),
            D("Up Top!", "High-five your crew.", "✌", "22b8e8", m => m.Get(Stat.HighFives), 1, 15, 60),
            D("Roughhouse", "Shove or hose down your crew.", "»", "ff7a2a", m => m.Get(Stat.Shoves), 1, 25, 100),
            D("Sticky Fingers", "\"Borrow\" fish.", "☾", "5a3ad8", m => m.fishStolen, 1, 10, 40),
            D("Night Shift", "Get away clean from a night job.", "♠", "3a4a9a", m => m.Get(Stat.Getaways), 1, 5, 15),
            D("Repeat Offender", "Get caught. Again.", "⚠", "ff5a5f", m => m.timesCaught, 1, 5, 15),
            D("Squish", "Step on a fish while wading in a tank.", "✗", "9a6a4a", m => m.Get(Stat.Squashed), 1, 5, 20),
            D("Butterfingers", "Lose fish. It happens.", "☠", "7a7f99", m => m.fishDied, 1, 10, 50),
            D("Cold-Blooded", "Finish jobs with a terrarium.", "♨", "d98a2b", m => m.Get(Stat.LandJobs), 1, 6, 20),
            D("Zookeeper", "Get to know different terrarium animals.", "☘", "7bb85a", m => m.DexLand(2), 3, 15, 40),
            D("Weather Maker", "Make it rain with the spray bottle.", "☂", "4aa8d8", m => m.Get(Stat.Mists), 20, 250, 1500, " squirts"),
            D("Nature Scaper", "Complete an aquascape in your own tank: all of its pieces, each in its place.", "❧", "4fae5a", m => m.Get(Stat.Scapes), 1, 5, 15),
            D("Two Worlds", "Finish jobs with a vivarium: land and water in one tank.", "≈", "3fae8a", m => m.Get(Stat.PoolJobs), 1, 5, 15),
            D("Peacekeeper", "Fill a vivarium of your own with three kinds that get along, in the pool and on land.", "☮", "6ac46a", m => m.Get(Stat.Worlds), 1, 4, 10),
            D("Taste Maker", "Give clients the tank of their dreams: a style score of 85% or more.", "❖", "d070e0", m => m.Get(Stat.Styled), 1, 6, 20),
            D("Crisis Manager", "Earn the bonus of a rush job, a VIP fish, runaways or a flood.", "‼", "e8504c", m => m.Get(Stat.Crises), 1, 8, 25),
            D("Bubble Bath", "Take the van through the Soapy Whale car wash.", "○", "36c0de", m => m.Get(Stat.Washes), 1, 8, 25),
            D("Stork Service", "Let your animals have a family in your own tanks: young ones hatched.", "♡", "ff6fa8", m => m.Get(Stat.Hatched), 3, 40, 200),
            D("Colour Blind Date", "Collect colour variants: albino, golden, neon, galaxy.", "◆", "ff9a2a", m => m.MorphCount(), 1, 10, 40),
            D("Exposure Therapy", "Help shy customers make friends with an animal on your hand.", "☺", "ff70a8", m => m.Get(Stat.Brave), 1, 6, 20),
            D("Bedside Manner", "Cure patients on the vet's treatment jobs.", "✚", "1fa39a", m => m.Get(Stat.Cured), 5, 40, 150),
        };

        static Def D(string name, string desc, string glyph, string col, Func<Meta, int> v, int a, int b, int c, string unit = "")
            => new Def { name = name, desc = desc, glyph = glyph, col = col, value = v, tiers = new[] { a, b, c }, unit = unit };

        public static readonly string[] TierNames = { "Bronze", "Silver", "Gold" };
        public static readonly string[] TierCols = { "d88a4a", "c8d0e0", "ffd23f" };

        public static int Value(Def d, Meta m)
        {
            try { return d.value(m); } catch { return 0; }
        }

        /// <summary>0 = none yet, 3 = gold.</summary>
        public static int Tier(Def d, Meta m)
        {
            int v = Value(d, m), t = 0;
            while (t < 3 && v >= d.tiers[t]) t++;
            return t;
        }

        public static int Earned(Meta m)
        {
            int n = 0;
            foreach (var d in All) n += Tier(d, m);
            return n;
        }

        public static int Max => All.Length * 3;

        public static string Num(int v, string unit)
        {
            string s = v >= 100000 ? (v / 1000) + "K" : v >= 10000 ? (v / 1000f).ToString("0.#") + "K" : v.ToString("#,0");
            return unit == " $" ? "$" + s : s + unit;
        }

        // ------------------------------------------------------------------ unlock toasts (each peer, local)
        /// <summary>Every unlock toasted so far, '|'-separated (for the automated tests).</summary>
        public static string ToastLog = "";
        static int[] seen;
        static World seenWorld;
        static float seenSince;

        /// <summary>Called on every Meta change. The first look at a new session (and its first seconds, while the save
        /// or the host's snapshot arrives) only records what is already earned; later tier-ups toast.</summary>
        public static void Check()
        {
            var w = World.I;
            var m = Meta.I;
            if (w == null || m == null) return;
            if (seen == null || seen.Length != All.Length) seen = new int[All.Length];
            bool baseline = seenWorld != w || Time.unscaledTime - seenSince < 3f;
            if (seenWorld != w) { seenWorld = w; seenSince = Time.unscaledTime; }
            int ups = 0;
            for (int i = 0; i < All.Length; i++) if (Tier(All[i], m) > seen[i]) ups++;
            if (ups > 3) baseline = true; // a whole save's worth arriving at once is not a moment to celebrate
            for (int i = 0; i < All.Length; i++)
            {
                int t = Tier(All[i], m);
                if (t > seen[i] && !baseline)
                {
                    ToastLog += "|" + All[i].name + " " + TierNames[t - 1];
                    HUD.Toast("TROPHY  " + All[i].glyph + "  " + All[i].name + "  <color=#" + TierCols[t - 1] + ">" + TierNames[t - 1].ToUpper() + "</color>", ToastKind.Good);
                    Sfx.Play(SfxId.LevelUp, 0.55f, 1.25f);
                }
                seen[i] = baseline ? t : Mathf.Max(seen[i], t); // (xp can drop when caught: don't toast the same level twice)
            }
        }
    }
}

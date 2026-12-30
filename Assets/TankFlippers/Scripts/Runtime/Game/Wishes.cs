using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Something goes wrong (or gets special) on a job. Saved by position: new ones at the END.</summary>
    public enum Twist : byte { None, Rush, Vip, Runaways, Flood, Count }

    /// <summary>What makes one job different from the next: the look a client dreams of (a style score that only ever adds a tip) and
    /// the twists (a rush job, a VIP fish, fish on the floor, a flooded room). Rules and texts; the server's side is WorldWish.cs.</summary>
    public static class Wishes
    {
        public struct Theme
        {
            public string key, name, col, dream, love, meh;
        }

        /// <summary>The themes, by <see cref="JobOffer.wish"/> (0 = no wish; saved by position). The key is <see cref="ItemDef.theme"/>.</summary>
        public static readonly Theme[] All =
        {
            new Theme { key = "", name = "", col = "ffffff", dream = "", love = "", meh = "" },
            new Theme { key = "nature", name = "Wild Nature", col = "4fae5a", dream = "It should look as if nobody had ever touched it.",
                love = "I can smell the forest. Is that good? It's good.", meh = "It's nice. It's just not very... outdoors." },
            new Theme { key = "reef", name = "Coral Reef", col = "ff6f91", dream = "Colours, corals, holiday feeling!",
                love = "I put sunscreen on to look at it!", meh = "I asked for a reef. This is more of a harbour." },
            new Theme { key = "zen", name = "Zen Garden", col = "7fb8a8", dream = "Calm. Stones. Nothing that squeaks.",
                love = "My pulse just went down to four.", meh = "I feel... slightly less than calm." },
            new Theme { key = "pirate", name = "Pirate Cove", col = "c8843a", dream = "Arrr! Treasure, wrecks, the whole ocean bottom!",
                love = "Shiver me timbers! I'm wearing the eye patch to work!", meh = "Where's the arrr in it?" },
            new Theme { key = "spooky", name = "Haunted Deep", col = "8a5ad8", dream = "The fish should sleep with the light on.",
                love = "I screamed. Twice. It's PERFECT.", meh = "My gran wasn't scared at all. Neither was her cat." },
            new Theme { key = "goofy", name = "Total Nonsense", col = "ffb020", dream = "If it makes no sense, I want two of it.",
                love = "I can't explain it to anyone. I love it!", meh = "It almost makes sense. That's the problem." },
            new Theme { key = "fantasy", name = "Fairy Kingdom", col = "d070e0", dream = "Castles! Crystals! A bit of magic!",
                love = "The fish have asked for tiny crowns.", meh = "The magic is still loading, I think." },
            new Theme { key = "luxury", name = "Pure Luxury", col = "e0b030", dream = "Money is no object. Taste isn't either.",
                love = "It's vulgar. It's glorious. It's ME.", meh = "It looks like it cost less than my shoes." },
            new Theme { key = "scifi", name = "Outer Space", col = "4aa8f0", dream = "The year 3000, but wet.",
                love = "The fish have made first contact!", meh = "It's more bus station than space station." },
        };

        public static Theme Of(JobOffer j) => All[j == null || j.wish >= All.Length ? 0 : j.wish];

        /// <summary>A piece that belongs to the theme (natural pieces without a theme of their own go with nature).</summary>
        public static bool Fits(ItemDef d, int wish)
        {
            if (d == null || wish <= 0 || wish >= All.Length) return false;
            string k = All[wish].key;
            return d.theme == k || k == "nature" && PropArt.IsNatural(d.model) && d.theme != "zen" && d.theme != "goofy";
        }

        /// <summary>Everything a client's order for this theme can hold.</summary>
        public static List<ItemDef> Pieces(int wish, Water w, List<ItemDef> pool)
        {
            var l = new List<ItemDef>();
            foreach (var d in pool)
                if (Fits(d, wish) && (d.water == Water.None || d.water == w) && !Rides.Afloats(d.model)) l.Add(d);
            return l;
        }

        /// <summary>The decor a job in this water can use at all.</summary>
        public static List<ItemDef> Pool(Water w)
        {
            var l = new List<ItemDef>();
            foreach (var d in ItemDB.All)
                if ((d.cat == ItemCat.Decor || d.cat == ItemCat.Plant) && (d.water == Water.None || d.water == w) && !d.hidden && !d.land
                    && Scapes.Loose(d))
                    l.Add(d);
            return l;
        }

        // ------------------------------------------------------------------ handing them out
        public const int TwistLevel = 3;
        /// <summary>Pieces a style score wants to see.</summary>
        public static int Wanted(JobOffer j) => Mathf.Max(3, j.decorWanted);

        /// <summary>Decorating jobs mostly come with a wish, every third job from level 3 on with a twist. Worked out from the job's own
        /// seed: the same offer always has the same trouble.</summary>
        public static void Dress(JobOffer j, int level)
        {
            if (j == null || j.story || j.Night || j.wish != 0 || j.twist != Twist.None) return;
            var rng = new System.Random(j.seed ^ 0x5a17);
            // (some clients only think of new decorations now)
            if (level >= 2 && !j.Has(Task.Rearrange) && CanDecorate(j) && rng.NextDouble() < 0.25)
            {
                j.tasks |= 1 << (int)Task.Rearrange;
                j.decorWanted = 2;
                j.pay += 18 + j.pay / 12;
                j.blurb += " They ordered new decorations - they're in the van.";
            }
            if (CanWish(j) && rng.NextDouble() < 0.85) Wish(j, rng);
            if (level < TwistLevel || rng.NextDouble() > 0.36) return;
            var l = new List<Twist>();
            for (var t = Twist.Rush; t < Twist.Count; t++) if (Can(j, t)) l.Add(t);
            if (l.Count > 0) Turn(j, l[rng.Next(l.Count)]);
        }

        /// <summary>The offers on the board that have none yet (not the job the crew is on).</summary>
        public static void Dress(Meta m)
        {
            if (!m.tutorialDone) return;
            foreach (var j in m.board) if (j != m.job) Dress(j, m.Level);
        }

        public static bool CanWish(JobOffer j) => j.Has(Task.Rearrange) && CanDecorate(j);

        static bool CanDecorate(JobOffer j) => j.Ill == Ailment.None && j.water != Water.Land && !Locations.IsPond(j.loc)
            && !Locations.Massive(j.loc) && (j.tasks & Scapes.JobBit) == 0;

        static void Wish(JobOffer j, System.Random rng)
        {
            var pool = Pool(j.water);
            var can = new List<int>();
            for (int i = 1; i < All.Length; i++) if (Pieces(i, j.water, pool).Count >= 3 && (All[i].key != "luxury" || j.stars >= 3)) can.Add(i);
            if (can.Count > 0) Wish(j, can[rng.Next(can.Count)]);
        }

        public static void Wish(JobOffer j, int wish)
        {
            j.wish = (byte)wish;
            j.decorWanted = Mathf.Clamp(j.decorWanted + 1, 3, 5);
            var t = All[wish];
            j.blurb += " Dream tank: <b>" + t.name + "</b>. \"" + t.dream + "\"";
        }

        public static bool Can(JobOffer j, Twist t)
        {
            if (j == null || j.story || j.Night || j.Ill != Ailment.None) return false;
            bool pond = Locations.IsPond(j.loc), huge = Locations.Massive(j.loc);
            switch (t)
            {
                case Twist.Rush: return !huge;
                case Twist.Vip: return !j.Setup && !huge && j.fish > 0;
                case Twist.Runaways: return !j.Setup && !huge && j.fish >= 3;
                case Twist.Flood: return !pond && !huge && !Locations.IsVenue(j.loc);
            }
            return false;
        }

        public static void Turn(JobOffer j, Twist t)
        {
            j.twist = t;
            var rng = new System.Random(j.seed ^ 0x77);
            string[] l = t == Twist.Rush ? RushText : t == Twist.Vip ? VipText : t == Twist.Runaways ? RunText : FloodText;
            j.blurb += " " + string.Format(l[rng.Next(l.Length)], VipName(j));
        }

        static readonly string[] RushText =
        {
            "<b>And hurry:</b> the in-laws ring the bell any minute.",
            "<b>And hurry:</b> a TV crew is on its way. The LIVE kind.",
            "<b>And hurry:</b> the guests are parking. All forty of them.",
        };
        static readonly string[] VipText =
        {
            "<b>Careful with {0}:</b> won three beauty contests and has a lawyer.",
            "<b>Careful with {0}:</b> insured for more than the house.",
            "<b>Careful with {0}:</b> 90,000 followers and very little patience.",
        };
        static readonly string[] RunText =
        {
            "<b>COME QUICKLY:</b> somebody left the lid off and they are all over the floor!",
            "<b>COME QUICKLY:</b> the cat found the tank. The tank's people found the carpet.",
        };
        static readonly string[] FloodText =
        {
            "<b>Bring the mop:</b> a hose came off last night. The slippers are floating.",
            "<b>Bring the mop:</b> the carpet has a tide now.",
        };

        static readonly string[] VipA = { "Sir", "Lady", "Count", "Princess", "Professor", "DJ", "Admiral", "Miss" };
        static readonly string[] VipB = { "Bubbles", "Finnegan", "Gillette", "Wobbleton", "Splashworth", "Chipchop", "Haddockson", "Moistington" };

        public static string VipName(JobOffer j) => VipA[(uint)j.seed % VipA.Length] + " " + VipB[(uint)(j.seed / 7) % VipB.Length];

        // ------------------------------------------------------------------ cards and the checklist
        public static string Title(Twist t) => t == Twist.Rush ? "RUSH JOB" : t == Twist.Vip ? "VIP FISH" : t == Twist.Runaways ? "RUNAWAYS"
            : t == Twist.Flood ? "FLOODED" : "";
        public static string Glyph(Twist t) => t == Twist.Rush ? "clock" : t == Twist.Vip ? "crown" : t == Twist.Runaways ? "fish" : "drop";
        public static string Col(Twist t) => t == Twist.Rush ? "e8504c" : t == Twist.Vip ? "d8a018" : t == Twist.Runaways ? "e8782c" : "3a86d8";

        /// <summary>What a card promises.</summary>
        public static string Promise(JobOffer j) => j.twist == Twist.Rush ? "up to +$" + RushPay(j, 0) + " if you're fast"
            : j.twist == Twist.Vip ? "+$" + VipPay(j, 1) + " if it stays happy"
            : j.twist == Twist.Runaways ? "+$" + RunPay(j, 1) + " if all are saved"
            : j.twist == Twist.Flood ? "+$" + FloodPay(j, 1) + " for a dry floor" : "";

        // ------------------------------------------------------------------ money (all of it on top of the pay)
        /// <summary>Seconds until the rush bonus has melted away.</summary>
        public static float RushTime(JobOffer j)
        {
            int n = 0;
            for (int i = 0; i < (int)Task.Count; i++) if (j.Has((Task)i)) n++;
            return Mathf.Round((150 + n * 42 + Jobs.Area(j.loc) * 26) / 10f) * 10f;
        }

        public static int RushPay(JobOffer j, float time)
        {
            float t = RushTime(j);
            return Mathf.RoundToInt(j.pay * 0.6f * Mathf.Clamp01((t - time) / (t * 0.75f)));
        }

        public static int VipPay(JobOffer j, float mood) => Mathf.RoundToInt(j.pay * 0.45f * Mathf.Clamp01(mood));
        /// <summary>The bill for a dead VIP (it comes on top of the usual one for a dead fish).</summary>
        public static int VipBill(JobOffer j) => Mathf.RoundToInt(j.pay * 0.4f);
        public static int RunPay(JobOffer j, float saved) => Mathf.RoundToInt(j.pay * 0.3f * Mathf.Clamp01(saved));
        public static int FloodPay(JobOffer j, float dry) => Mathf.RoundToInt(j.pay * 0.3f * Mathf.InverseLerp(0.4f, 1f, dry));

        /// <summary>The tip for the look: nothing below 45 %, all of it from 92 % on.</summary>
        public static float Tip(float style) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.92f, style));
        public static int StylePay(JobOffer j, float style) => Mathf.RoundToInt(j.pay * 0.4f * Tip(style));

        // ------------------------------------------------------------------ what the style score is still missing
        public enum Hint : byte { Love, First, More, Wrong, Twins, Spread, Crowded, Tall, Fallen }

        public static string Say(Hint h, JobOffer j)
        {
            string t = Of(j).name;
            switch (h)
            {
                case Hint.First: return "Open the client's boxes: some of it is " + t;
                case Hint.More: return "More pieces that say \"" + t + "\"";
                case Hint.Wrong: return "Something in there doesn't fit the theme";
                case Hint.Twins: return "Different pieces, not twins";
                case Hint.Spread: return "Spread them over the whole tank";
                case Hint.Crowded: return "They stand on each other's toes";
                case Hint.Tall: return "Tall ones to the back, small ones in front";
                case Hint.Fallen: return "Something isn't standing straight";
            }
            return "The client is going to love it!";
        }
    }
}

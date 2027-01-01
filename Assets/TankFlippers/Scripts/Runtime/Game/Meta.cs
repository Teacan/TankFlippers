using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum Task : byte
    {
        Catch, Drain, GlassIn, GlassOut, Gravel, Decor, Equip, Refill, Return, Junk, Rearrange, GravelSwap, Pour, Install, Stock, Poach,
        Heist, Getaway, Climate, Treat, WaterChange, Count
    }

    public class JobOffer
    {
        public int loc, seed, pay, stars;
        public string title, client, blurb;
        public Water water;
        public int tasks;              // bitmask of Task
        public int fish, broken, junk, decorWanted, dirt; // dirt 0..255
        public bool story;
        /// <summary>The look the client dreams of (<see cref="Wishes.All"/>, 0 = none) and what is special about today. Not in Write / Read:
        /// saves had no room for them there, <see cref="Meta"/> writes them at its end.</summary>
        public byte wish;
        public Twist twist;
        public bool Has(Task t) => (tasks & (1 << (int)t)) != 0;
        /// <summary>A brand-new bare tank to set up from scratch (gravel, decor, gear, water, fish).</summary>
        public bool Setup => Has(Task.Stock);
        /// <summary>The client's (first) tank is a vivarium: land, a pool, and everybody who lives in and around it.</summary>
        public bool Viv => water == Water.Land && (tasks & Scapes.VivBit) != 0;
        /// <summary>What the patients have (treatment jobs only, see <see cref="VetJobs"/>).</summary>
        public Ailment Ill => (Ailment)((tasks >> VetJobs.Shift) & 7);
        /// <summary>A night job (poaching on the lake, a fish heist): no pay, the loot is hot fish.</summary>
        public bool Night => Has(Task.Poach) || Has(Task.Heist);

        public void Write(W w)
        {
            w.I(loc).I(seed).I(pay).I(stars).Str(title).Str(client).Str(blurb).B((byte)water).I(tasks).I(fish).I(broken).I(junk)
                .I(decorWanted).I(dirt).Bo(story);
        }

        public static JobOffer Read(R r)
        {
            return new JobOffer { loc = r.I(), seed = r.I(), pay = r.I(), stars = r.I(), title = r.Str(), client = r.Str(), blurb = r.Str(),
                water = (Water)r.B(), tasks = r.I(), fish = r.I(), broken = r.I(), junk = r.I(), decorWanted = r.I(), dirt = r.I(),
                story = r.Bo() };
        }
    }

    public class Msg { public string from, text; public int day; public bool read; }

    public enum Perk : byte
    {
        ElbowGrease, ThirstySponge, PressurePump, SmoothTalker, Haggler, Sneakers, FishWhisperer, EagleEye, Count
    }

    /// <summary>Level perks: one point per level after the first, spent in the Perks phone app.</summary>
    public static class Perks
    {
        public struct Def { public Perk id; public string name, glyph, col, desc; public int max, level; }
        public static readonly Def[] All =
        {
            new Def { id = Perk.ElbowGrease, name = "Elbow Grease", glyph = "✦", col = "ff8a2a", max = 3, level = 2,
                desc = "Scrubbing tools clean <b>15%</b> faster per rank." },
            new Def { id = Perk.ThirstySponge, name = "Thirsty Sponge", glyph = "◍", col = "ffd23f", max = 2, level = 2,
                desc = "Your sponge holds <b>40%</b> more grime per rank before it needs wringing." },
            new Def { id = Perk.EagleEye, name = "Eagle Eye", glyph = "◉", col = "ffe35a", max = 2, level = 2,
                desc = "The last specks of dirt get a glowing <b>outline</b>. Rank 2: much earlier." },
            new Def { id = Perk.Sneakers, name = "Comfy Sneakers", glyph = "»", col = "40d0ff", max = 2, level = 2,
                desc = "Walk and run <b>8%</b> faster per rank." },
            new Def { id = Perk.PressurePump, name = "Pressure Pump", glyph = "≋", col = "2ee6d6", max = 2, level = 3,
                desc = "Hoses fill and drain tanks <b>35%</b> faster per rank." },
            new Def { id = Perk.SmoothTalker, name = "Smooth Talker", glyph = "☺", col = "ff4fa0", max = 3, level = 3,
                desc = "Clients pay <b>8%</b> more per rank." },
            new Def { id = Perk.Haggler, name = "Haggler", glyph = "%", col = "8cff5a", max = 2, level = 4,
                desc = "<b>10%</b> off everything at AquaMart and FishMart per rank." },
            new Def { id = Perk.FishWhisperer, name = "Fish Whisperer", glyph = "♥", col = "9a5aff", max = 2, level = 5,
                desc = "Fish last <b>50%</b> longer per rank on dry gravel, without air or in the wrong water." },
        };

        public static Def Get(Perk p)
        {
            foreach (var d in All) if (d.id == p) return d;
            return All[0];
        }

        /// <summary>Level needed for the next rank: the first at <see cref="Def.level"/>, then every 3 levels.</summary>
        public static int LevelFor(Def d, int rank) => d.level + rank * 3;
    }

    /// <summary>Global, replicated progression state. Server owns it, clients receive full copies.</summary>
    public class Meta
    {
        public static Meta I = new Meta();
        public static event Action OnChanged;
        public static void Changed() { OnChanged?.Invoke(); }

        public int money = 150, debt = 25000, xp, day = 1, story;
        public int[] supplies = new int[4];       // 0 salt, 1 spare parts, 2 food
        public byte[] dex = new byte[256];        // 0 unknown, 1 seen, 2 caught
        public List<int> upgrades = new List<int>();
        public List<JobOffer> board = new List<JobOffer>();
        public int active = -1;                   // index in board
        public JobOffer job;                      // copy of the active job
        public float[] prog = new float[(int)Task.Count];
        public float jobTime;
        public int jobsDone, fishSaved, fishStolen, timesCaught, fishSold, fishDied;
        public List<Msg> inbox = new List<Msg>();
        public string shopName = "Barnaby's Bubbles";
        /// <summary>The sign at the shop's door says CLOSED: nobody comes in (see ShopSign).</summary>
        public bool closed;
        /// <summary>The first pictures and plants have been put up in the shop (World.FirstDecor).</summary>
        public bool decorated;
        public bool tutorialDone;
        /// <summary>The wish and the twist of the job the crew is on (World.WishProgress): style score, what it lacks, how the twist goes
        /// (0..1), and the VIP's fish number (-1 = none).</summary>
        public float style, twist;
        public Wishes.Hint styleHint;
        public int vip = -1;
        /// <summary>The town's clock: hours since the midnight before day 1 (DayTime). Runs on every PC, the server's counts.</summary>
        public float hours = DayTime.Morning;
        /// <summary>How muddy the shop van is, 0..1 (it comes a little dusty; the car wash cleans it).</summary>
        public float vanDirt = 0.36f;
        public int ended;
        public byte[] perks = new byte[16];
        /// <summary>The colours of each species that lived in the shop so far (bit 0 = <see cref="Morph.Albino"/>...), the Fishdex rewards
        /// already picked up (<see cref="DexGoals"/>, a bit each), and the day the FishMart's special was last bought.</summary>
        public readonly byte[] morphs = new byte[256];
        public int dexPaid, specialDay;
        /// <summary>The pens of the Reef Nursery we rent, one bit each (SeaPen).</summary>
        public int pens;

        /// <summary>One-off gifts already sent (bit 0: Barnaby's cleaning table).</summary>
        public int gifts;
        /// <summary>The shop's interior (see <see cref="ShopLooks"/>): what is up on each of the four surfaces, and a bit per
        /// wallpaper / floor that is paid for.</summary>
        public readonly byte[] look = new byte[ShopLooks.Parts];
        public readonly int[] lookOwned = { 1, 1, 1, 1 };
        /// <summary>Things a level-up brought into the shops that nobody has got yet: they wear a NEW sign there. `freshLevel` = the
        /// level this list is up to date with.</summary>
        public readonly HashSet<int> fresh = new HashSet<int>();
        public int freshLevel = 1;

        /// <summary>Server: puts everything the last level-ups unlocked on the list; how many things that were.</summary>
        public int Unlocked()
        {
            int l = Level, n = 0;
            if (l <= freshLevel) return 0;
            foreach (var d in ItemDB.All)
                if (!d.hidden && d.rep > freshLevel && d.rep <= l && !upgrades.Contains(d.id) && fresh.Add(d.id)) n++;
            freshLevel = l;
            return n;
        }

        /// <summary>FishBay: listings bought today (bit per listing), valid while bayDay == day.</summary>
        public int bayDay = -1, bayBought;
        /// <summary>Police interest 0..100: selling hot (stolen) fish raises it, more for every one sold the same day;
        /// it cools off overnight. At 100 the police raid the shop.</summary>
        public float heat;
        public int hotSold;
        /// <summary>Career counters (see <see cref="Stat"/>), for trophies and the stats page.</summary>
        public int[] stats = new int[(int)Stat.Count];
        public int Get(Stat s) => stats[(int)s];
        /// <summary>Glass Act: the custom tank being built (packed spec, -1 = none) and seconds left / in total.</summary>
        public int orderSpec = -1;
        public float orderLeft, orderTotal;

        public int Rank(Perk p) => perks[(int)p];

        public int PerksSpent
        {
            get
            {
                int n = 0;
                foreach (var b in perks) n += b;
                return n;
            }
        }

        public int PerkPoints => Mathf.Max(0, Level - 1 - PerksSpent);
        public float CleanMul => 1f + 0.15f * Rank(Perk.ElbowGrease);
        public float GrimeMul => 1f / (1f + 0.4f * Rank(Perk.ThirstySponge));
        public float HoseMul => 1f + 0.35f * Rank(Perk.PressurePump);
        public float PayMul => 1f + 0.08f * Rank(Perk.SmoothTalker);
        public float SpeedMul => 1f + 0.08f * Rank(Perk.Sneakers);
        /// <summary>Multiplies how fast fish suffer (dry, no air, wrong water).</summary>
        public float HardyMul => 1f / (1f + 0.5f * Rank(Perk.FishWhisperer));
        public int Price(int basePrice) => Mathf.Max(1, Mathf.RoundToInt(basePrice * (1f - 0.1f * Rank(Perk.Haggler))));

        /// <summary>How hard a tool of this tier cleans. The starter tools are deliberately weak (a cheap sponge
        /// smears more than it lifts): every upgrade is a jump you feel.</summary>
        public static float TierPower(int tier) => tier >= 3 ? 2.3f : tier == 2 ? 1.3f : 0.6f;

        public static readonly int[] LevelXp = { 0, 200, 600, 1200, 2050, 3200, 4700, 6600, 9000, 12000, 16000, 21000, 27000 };
        /// <summary>The level curve before it was slowed down (saves without an <see cref="XpCurve"/> mark use it).</summary>
        static readonly int[] OldLevelXp = { 0, 120, 350, 700, 1200, 1900, 2800, 4000, 5500, 7500, 10000 };
        const int XpCurve = 2;

        /// <summary>The same level and progress into it on the new curve (old saves keep their level).</summary>
        static int RescaleXp(int x)
        {
            int last = OldLevelXp.Length - 1;
            if (x >= OldLevelXp[last]) return Mathf.RoundToInt(x * (LevelXp[last] / (float)OldLevelXp[last]));
            int l = 0;
            while (l + 1 < OldLevelXp.Length && x >= OldLevelXp[l + 1]) l++;
            float f = (x - OldLevelXp[l]) / (float)(OldLevelXp[l + 1] - OldLevelXp[l]);
            return Mathf.RoundToInt(LevelXp[l] + f * (LevelXp[l + 1] - LevelXp[l]));
        }

        public int Level
        {
            get
            {
                int l = 0;
                while (l + 1 < LevelXp.Length && xp >= LevelXp[l + 1]) l++;
                return l + 1;
            }
        }

        public float LevelProgress
        {
            get
            {
                int l = Level - 1;
                if (l + 1 >= LevelXp.Length) return 1f;
                return (xp - LevelXp[l]) / (float)(LevelXp[l + 1] - LevelXp[l]);
            }
        }

        public int ToolTier(ToolId t)
        {
            int best = t == ToolId.Washer ? 0 : 1;
            foreach (var id in upgrades)
            {
                var d = ItemDB.Get(id);
                if (d != null && d.tool == t && d.cat == ItemCat.Tool) best = Mathf.Max(best, d.tier);
            }
            return best;
        }

        public bool HasTool(ToolId t) => t != ToolId.Washer || ToolTier(ToolId.Washer) > 0;

        /// <summary>Dirt (m² of thick grime) a sponge of this tier takes before it is full and only smears: half a filthy pane for
        /// the starter sponge, both sides of a normal one for the Magnet Sponge.</summary>
        public static float SpongeCap(int tier) => tier >= 3 ? 0.5f : tier == 2 ? 0.27f : 0.12f;

        /// <summary>Gear that is no longer in the game (the magnet scraper) is bought back at full price.</summary>
        void Recall()
        {
            if (!upgrades.Contains(ItemDB.RetiredScraper)) return;
            int back = 0;
            while (upgrades.Remove(ItemDB.RetiredScraper)) back += ItemDB.Get(ItemDB.RetiredScraper).price;
            money += back;
            AddMsg("AquaMart",
                "PRODUCT RECALL: magnet scrapers. Too many of them met too many fingers. We put $" + back
                    + " back on your account. Scrub the inside of the glass with your Algae Brush, or save up for the Magnet Sponge: it does both sides at once.");
        }

        public int DexCount(int lvl)
        {
            int n = 0;
            for (int i = 0; i < FishDB.Count; i++) if (dex[i] >= lvl) n++;
            return n;
        }

        /// <summary>How many different colour variants the crew has collected.</summary>
        public int MorphCount()
        {
            int n = 0;
            foreach (byte b in morphs) for (int i = 0; i < Morphs.Kinds; i++) if ((b & 1 << i) != 0) n++;
            return n;
        }

        public bool HasMorph(FishSpecies s, Morph m) => (morphs[s.Root.id] & 1 << (int)m - 1) != 0;

        /// <summary>The same for the terrarium animals only.</summary>
        public int DexLand(int lvl)
        {
            int n = 0;
            for (int i = 0; i < FishDB.Count; i++) if (dex[i] >= lvl && FishDB.Get(i).critter != null) n++;
            return n;
        }

        public void Write(W w)
        {
            w.I(money).I(debt).I(xp).I(day).I(story);
            for (int i = 0; i < supplies.Length; i++) w.I(supplies[i]);
            w.Bytes(dex);
            w.I(upgrades.Count);
            foreach (var u in upgrades) w.I(u);
            w.I(board.Count);
            foreach (var b in board) b.Write(w);
            w.I(active);
            w.Bo(job != null);
            job?.Write(w);
            for (int i = 0; i < LegacyTasks; i++) w.F(prog[i]);
            w.F(jobTime);
            w.I(jobsDone).I(fishSaved).I(fishStolen).I(timesCaught).I(fishSold).I(fishDied);
            w.I(inbox.Count);
            foreach (var m in inbox) w.Str(m.from).Str(m.text).I(m.day).Bo(m.read);
            w.Str(shopName).Bo(tutorialDone).I(ended);
            // appended later (older saves end above; Read checks for more)
            w.Bytes(perks);
            w.U16((ushort)(prog.Length - LegacyTasks));
            for (int i = LegacyTasks; i < prog.Length; i++) w.F(prog[i]);
            w.I(gifts);
            w.I(bayDay).I(bayBought);
            w.F(heat).I(hotSold);
            w.U16((ushort)stats.Length);
            foreach (var v in stats) w.I(v);
            w.I(orderSpec).F(orderLeft).F(orderTotal);
            w.I(XpCurve);
            for (int i = 0; i < ShopLooks.Parts; i++) w.B(look[i]).I(lookOwned[i]);
            w.I(freshLevel).U16((ushort)fresh.Count);
            foreach (int id in fresh) w.I(id);
            w.Bo(closed);
            w.Bo(decorated);
            WriteWishes(w);
            w.F(hours);
            w.F(vanDirt);
            w.Bytes(morphs);
            w.I(dexPaid).I(specialDay);
            w.I(pens);
        }

        /// <summary>Tasks that existed when the save format was fixed; newer ones are written at the end.</summary>
        const int LegacyTasks = 11;

        public void Read(R r)
        {
            money = r.I();
            debt = r.I();
            xp = r.I();
            day = r.I();
            story = r.I();
            for (int i = 0; i < supplies.Length; i++) supplies[i] = r.I();
            var d = r.Bytes();
            Array.Copy(d, dex, Mathf.Min(d.Length, dex.Length));
            upgrades.Clear();
            int n = r.I();
            for (int i = 0; i < n; i++) upgrades.Add(r.I());
            board.Clear();
            n = r.I();
            for (int i = 0; i < n; i++) board.Add(JobOffer.Read(r));
            active = r.I();
            job = r.Bo() ? JobOffer.Read(r) : null;
            for (int i = 0; i < LegacyTasks; i++) prog[i] = r.F();
            for (int i = LegacyTasks; i < prog.Length; i++) prog[i] = 0;
            jobTime = r.F();
            jobsDone = r.I();
            fishSaved = r.I();
            fishStolen = r.I();
            timesCaught = r.I();
            fishSold = r.I();
            fishDied = r.I();
            inbox.Clear();
            n = r.I();
            for (int i = 0; i < n; i++) inbox.Add(new Msg { from = r.Str(), text = r.Str(), day = r.I(), read = r.Bo() });
            shopName = r.Str();
            tutorialDone = r.Bo();
            ended = r.I();
            Array.Clear(perks, 0, perks.Length);
            if (r.More) { var pk = r.Bytes(); Array.Copy(pk, perks, Mathf.Min(pk.Length, perks.Length)); }
            if (r.More)
            {
                int nx = r.U16();
                for (int i = 0; i < nx; i++)
                {
                    float v = r.F();
                    if (LegacyTasks + i < prog.Length) prog[LegacyTasks + i] = v;
                }
            }
            gifts = r.More ? r.I() : 0;
            if (r.More) { bayDay = r.I(); bayBought = r.I(); } else { bayDay = -1; bayBought = 0; }
            if (r.More) { heat = r.F(); hotSold = r.I(); } else { heat = 0; hotSold = 0; }
            Array.Clear(stats, 0, stats.Length);
            if (r.More)
            {
                int ns = r.U16();
                for (int i = 0; i < ns; i++)
                {
                    int v = r.I();
                    if (i < stats.Length) stats[i] = v;
                }
            }
            if (r.More)
            {
                orderSpec = r.I();
                orderLeft = r.F();
                orderTotal = r.F();
            }
            else { orderSpec = -1; orderLeft = orderTotal = 0; }
            int curve = r.More ? r.I() : 1;
            if (curve < XpCurve) xp = RescaleXp(xp);
            bool hasLook = r.More;
            for (int i = 0; i < ShopLooks.Parts; i++)
            {
                look[i] = hasLook ? r.B() : (byte)0;
                lookOwned[i] = (hasLook ? r.I() : 0) | 1;
                if (look[i] >= ShopLooks.All[i].Length) look[i] = 0;
            }
            fresh.Clear();
            freshLevel = r.More ? r.I() : Level;
            if (r.More)
            {
                int nf = r.U16();
                for (int i = 0; i < nf; i++) fresh.Add(r.I());
            }
            closed = r.More && r.Bo();
            decorated = r.More && r.Bo();
            ReadWishes(r);
            hours = r.More ? r.F() : DayTime.Morning;
            vanDirt = r.More ? r.F() : 0.36f;
            Array.Clear(morphs, 0, morphs.Length);
            if (r.More)
            {
                var mb = r.Bytes();
                Array.Copy(mb, morphs, Mathf.Min(mb.Length, morphs.Length));
            }
            dexPaid = r.More ? r.I() : 0;
            specialDay = r.More ? r.I() : 0;
            pens = r.More ? r.I() : 0;
            Recall();
        }

        void WriteWishes(W w)
        {
            w.U16((ushort)board.Count);
            foreach (var b in board) w.B(b.wish).B((byte)b.twist);
            w.B(job != null ? job.wish : (byte)0).B(job != null ? (byte)job.twist : (byte)0);
            w.F(style).B((byte)styleHint).F(twist).I(vip);
        }

        void ReadWishes(R r)
        {
            style = twist = 0;
            vip = -1;
            if (!r.More) return;
            int n = r.U16();
            for (int i = 0; i < n; i++)
            {
                byte a = r.B(), b = r.B();
                if (i < board.Count) { board[i].wish = a; board[i].twist = (Twist)b; }
            }
            byte ja = r.B(), jb = r.B();
            if (job != null) { job.wish = ja; job.twist = (Twist)jb; }
            style = r.F();
            styleHint = (Wishes.Hint)r.B();
            twist = r.F();
            vip = r.I();
        }

        public int Unread
        {
            get
            {
                int n = 0;
                foreach (var m in inbox) if (!m.read) n++;
                return n;
            }
        }

        public void AddMsg(string from, string text)
        {
            inbox.Insert(0, new Msg { from = from, text = text, day = day });
            if (inbox.Count > 40) inbox.RemoveAt(inbox.Count - 1);
        }
    }
}

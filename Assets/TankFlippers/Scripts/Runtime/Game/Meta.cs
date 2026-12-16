using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum Task : byte { Catch, Drain, GlassIn, GlassOut, Gravel, Decor, Equip, Refill, Return, Junk, Rearrange, Count }

    public class JobOffer
    {
        public int loc, seed, pay, stars;
        public string title, client, blurb;
        public Water water;
        public int tasks;              // bitmask of Task
        public int fish, broken, junk, decorWanted, dirt; // dirt 0..255
        public bool story;
        public bool Has(Task t) => (tasks & (1 << (int)t)) != 0;

        public void Write(W w)
        {
            w.I(loc).I(seed).I(pay).I(stars).Str(title).Str(client).Str(blurb).B((byte)water).I(tasks).I(fish).I(broken).I(junk).I(decorWanted).I(dirt).Bo(story);
        }
        public static JobOffer Read(R r)
        {
            return new JobOffer { loc = r.I(), seed = r.I(), pay = r.I(), stars = r.I(), title = r.Str(), client = r.Str(), blurb = r.Str(), water = (Water)r.B(), tasks = r.I(), fish = r.I(), broken = r.I(), junk = r.I(), decorWanted = r.I(), dirt = r.I(), story = r.Bo() };
        }
    }

    public class Msg { public string from, text; public int day; public bool read; }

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
        public bool tutorialDone;
        public int ended;

        public static readonly int[] LevelXp = { 0, 120, 350, 700, 1200, 1900, 2800, 4000, 5500, 7500, 10000 };
        public int Level { get { int l = 0; while (l + 1 < LevelXp.Length && xp >= LevelXp[l + 1]) l++; return l + 1; } }
        public float LevelProgress
        {
            get
            {
                int l = Level - 1; if (l + 1 >= LevelXp.Length) return 1f;
                return (xp - LevelXp[l]) / (float)(LevelXp[l + 1] - LevelXp[l]);
            }
        }

        public int ToolTier(ToolId t)
        {
            int best = t == ToolId.Washer ? 0 : 1;
            foreach (var id in upgrades) { var d = ItemDB.Get(id); if (d != null && d.tool == t && d.cat == ItemCat.Tool) best = Mathf.Max(best, d.tier); }
            return best;
        }

        public bool HasTool(ToolId t) => t != ToolId.Washer || ToolTier(ToolId.Washer) > 0;

        public int DexCount(int lvl) { int n = 0; for (int i = 0; i < FishDB.Count; i++) if (dex[i] >= lvl) n++; return n; }

        public void Write(W w)
        {
            w.I(money).I(debt).I(xp).I(day).I(story);
            for (int i = 0; i < supplies.Length; i++) w.I(supplies[i]);
            w.Bytes(dex);
            w.I(upgrades.Count); foreach (var u in upgrades) w.I(u);
            w.I(board.Count); foreach (var b in board) b.Write(w);
            w.I(active);
            w.Bo(job != null); job?.Write(w);
            for (int i = 0; i < prog.Length; i++) w.F(prog[i]);
            w.F(jobTime);
            w.I(jobsDone).I(fishSaved).I(fishStolen).I(timesCaught).I(fishSold).I(fishDied);
            w.I(inbox.Count); foreach (var m in inbox) w.Str(m.from).Str(m.text).I(m.day).Bo(m.read);
            w.Str(shopName).Bo(tutorialDone).I(ended);
        }

        public void Read(R r)
        {
            money = r.I(); debt = r.I(); xp = r.I(); day = r.I(); story = r.I();
            for (int i = 0; i < supplies.Length; i++) supplies[i] = r.I();
            var d = r.Bytes(); Array.Copy(d, dex, Mathf.Min(d.Length, dex.Length));
            upgrades.Clear(); int n = r.I(); for (int i = 0; i < n; i++) upgrades.Add(r.I());
            board.Clear(); n = r.I(); for (int i = 0; i < n; i++) board.Add(JobOffer.Read(r));
            active = r.I();
            job = r.Bo() ? JobOffer.Read(r) : null;
            for (int i = 0; i < prog.Length; i++) prog[i] = r.F();
            jobTime = r.F();
            jobsDone = r.I(); fishSaved = r.I(); fishStolen = r.I(); timesCaught = r.I(); fishSold = r.I(); fishDied = r.I();
            inbox.Clear(); n = r.I(); for (int i = 0; i < n; i++) inbox.Add(new Msg { from = r.Str(), text = r.Str(), day = r.I(), read = r.Bo() });
            shopName = r.Str(); tutorialDone = r.Bo(); ended = r.I();
        }

        public int Unread { get { int n = 0; foreach (var m in inbox) if (!m.read) n++; return n; } }

        public void AddMsg(string from, string text)
        {
            inbox.Insert(0, new Msg { from = from, text = text, day = day });
            if (inbox.Count > 40) inbox.RemoveAt(inbox.Count - 1);
        }
    }
}

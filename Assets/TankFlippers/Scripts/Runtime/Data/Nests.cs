using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>
    /// Terrarium families. A coat ("Albino Leopard Gecko") is a species of its own here, so a family is everybody with the same Latin
    /// name: the wild one and its coats. Two grown-ups of a family (or the parents of one of the <see cref="Mixed"/>) that like their
    /// terrarium leave eggs overnight. Unlike fish eggs these need an incubator (<see cref="Hatchery"/>) at the right temperature.
    /// Everything happens in World.NestNight.
    /// </summary>
    public static class Nests
    {
        /// <summary>The four that nobody can buy. Parents by family.</summary>
        public static readonly Hybrid[] Mixed =
        {
            new Hybrid { a = "Leopard Gecko", b = "Bearded Dragon", kid = "Leopard Dragon" },
            new Hybrid { a = "Ball Python", b = "Corn Snake", kid = "Popcorn Snake" },
            new Hybrid { a = "Red-eyed Tree Frog", b = "Blue Poison Dart Frog", kid = "Bubblegum Frog" },
            new Hybrid { a = "Veiled Chameleon", b = "Panther Chameleon", kid = "Undecided Chameleon" },
        };

        static Dictionary<string, List<FishSpecies>> families;
        static int first = -1;

        /// <summary>The number of the first land animal: eggs are packed counting from there.</summary>
        static int First
        {
            get
            {
                if (first < 0) first = FishDB.All.Find(s => s.critter != null).id;
                return first;
            }
        }

        /// <summary>The wild one and all of its coats, the wild one first.</summary>
        public static List<FishSpecies> Kin(FishSpecies s)
        {
            if (families == null)
            {
                families = new Dictionary<string, List<FishSpecies>>();
                foreach (var x in FishDB.All)
                {
                    if (x.critter == null) continue;
                    if (!families.TryGetValue(x.latin, out var l)) families[x.latin] = l = new List<FishSpecies>();
                    l.Add(x);
                }
            }
            return families[s.latin];
        }

        /// <summary>The wild form of an animal (itself, most of the time).</summary>
        public static FishSpecies Wild(FishSpecies s) => s.critter == null ? s.Root : Kin(s)[0];

        /// <summary>What two animals have together: their own kind, one of the four, or nothing (null).</summary>
        public static FishSpecies Match(FishSpecies x, FishSpecies y)
        {
            if (x.critter == null || y.critter == null) return null;
            FishSpecies a = Wild(x), b = Wild(y);
            if (a == b) return a;
            foreach (var h in Mixed) if (h.Of(a, b)) return h.Kid;
            return null;
        }

        /// <summary>Mourning geckos are all sisters. They never needed anybody.</summary>
        static bool Alone(FishSpecies s) => s.critter.model == "MourningGecko";

        /// <summary>How many animals a terrarium has room for before nobody wants children any more.</summary>
        public static int Cap(TankRt t) => Mathf.Clamp(Mathf.RoundToInt(t.v.spec.size.x * t.v.spec.size.z * 11f), 4, 14);

        static readonly List<FishRt> grown = new List<FishRt>();
        static readonly List<Breeding.Look> couples = new List<Breeding.Look>();

        /// <summary>The couples of a terrarium of your own, the likeliest first.</summary>
        public static List<Breeding.Look> Couples(World w, TankRt t)
        {
            couples.Clear();
            grown.Clear();
            if (w == null || t == null || !t.shop || !t.Land || t.v == null) return couples;
            int all = 0;
            foreach (var f in w.fish.Values)
            {
                if (f.c != FC.Tank || f.cid != t.id || f.a.state == FishState.Dead || f.a.sp.critter == null) continue;
                all++;
                if (f.young == 0 && f.a.sick < 0.3f) grown.Add(f);
            }
            if (grown.Count == 0) return couples;
            grown.Sort((x, y) => x.a.uid.CompareTo(y.a.uid));
            string need = null;
            float mood = 1f;
            for (int i = 0; i < grown.Count; i++)
                for (int k = Alone(grown[i].a.sp) ? i : i + 1; k < grown.Count; k++)
                {
                    var kid = Match(grown[i].a.sp, grown[k].a.sp);
                    if (kid == null) continue;
                    if (need == null) need = Need(w, t, all, out mood);
                    int same = couples.FindIndex(c => c.kid == kid);
                    var l = new Breeding.Look { pair = true, a = grown[i], b = grown[k], kid = kid, need = need,
                        chance = need.Length > 0 ? 0f : Mathf.Clamp(Breeding.Luck(kid) * mood, 0.01f, 0.95f) };
                    // (a coat comes first: that is what the breeder is waiting for)
                    if (same < 0) couples.Add(l);
                    else if (Coats(l) > Coats(couples[same])) couples[same] = l;
                }
            couples.Sort((x, y) => y.chance != x.chance ? y.chance.CompareTo(x.chance) : x.kid.id.CompareTo(y.kid.id));
            return couples;
        }

        static int Coats(Breeding.Look l) => (l.a.a.sp != Wild(l.a.a.sp) ? 1 : 0) + (l.b.a.sp != Wild(l.b.a.sp) ? 1 : 0)
            + (l.a.a.sp != Wild(l.a.a.sp) && l.a.a.sp == l.b.a.sp ? 1 : 0);

        static string Need(World w, TankRt t, int all, out float mood)
        {
            mood = 1f;
            int hide = 0;
            foreach (var p in w.props.Values)
            {
                if (p.tank != t.id || p.slot >= 0) continue;
                if (p.def.model == PM.EggNest) return "the eggs taken out first";
                if (!p.broken && (p.def.cat == ItemCat.Decor || p.def.cat == ItemCat.Plant)) hide++;
            }
            float glass = (t.v.AvgGlassAbsClean(0) + t.v.AvgGlassAbsClean(1)) * 0.5f;
            if (!w.ClimateOk(t)) return "the right climate";
            if (glass < 0.55f) return "a cleaner terrarium";
            if (w.Mess(t.id) >= 3) return "somebody to pick up the droppings";
            if (hide == 0) return "something to hide behind";
            if (all >= Cap(t)) return "more room (" + all + " of " + Cap(t) + ")";
            mood = (hide == 1 ? 0.8f : hide == 2 ? 0.9f : 1f) * Mathf.Lerp(0.7f, 1f, Mathf.InverseLerp(0.55f, 0.9f, glass)) * (t.fed ? 1.2f : 0.85f);
            return "";
        }

        /// <summary>The most eggs that lie in one nest.</summary>
        public const int Most = 4;

        public static int Litter(System.Random rng, FishSpecies s) => s.rarity == Rarity.Common ? rng.Next(2, Most + 1)
            : s.rarity == Rarity.Uncommon ? rng.Next(2, 4)
            : s.rarity == Rarity.Rare ? rng.Next(1, 4)
            : s.rarity == Rarity.Epic ? rng.Next(1, 3)
            : 1;

        /// <summary>One child: two parents in the same coat pass it on three times out of four, one alone about every third time, and now and
        /// then somebody comes out in a coat nobody in the family wears.</summary>
        public static FishSpecies Child(System.Random rng, FishSpecies kid, FishSpecies a, FishSpecies b)
        {
            var wild = Wild(a);
            if (kid != wild || wild != Wild(b)) return kid;
            double r = rng.NextDouble();
            if (a == b && a != wild) { if (r < 0.75) return a; }
            else if (a != wild && r < 0.35) return a;
            else if (b != wild && r >= 0.35 && r < 0.7) return b;
            var kin = Kin(wild);
            return kin.Count > 1 && rng.NextDouble() < 0.06 ? kin[rng.Next(1, kin.Count)] : wild;
        }

        // ------------------------------------------------------------------ what is in the eggs: up to four animals in one number
        public static int Pack(IList<int> kids)
        {
            int v = 0;
            for (int i = 0; i < kids.Count && i < Most; i++) v |= (kids[i] - First & 127) << i * 7;
            return v;
        }

        public static FishSpecies Kid(int packed, int i) => FishDB.Get(First + (packed >> i * 7 & 127));

        /// <summary>"3 Leopard Gecko eggs"; what a mixed couple gets is nobody's business before it hatches.</summary>
        public static string Name(int packed, int n)
        {
            var s = Kid(packed, 0);
            return (s.bred ? n + " very odd" : n + " " + Wild(s).name) + (n == 1 ? " egg" : " eggs");
        }

        /// <summary>The temperature eggs like best, °C: near the warm end of what their parents like.</summary>
        public static float Warmth(FishSpecies s)
        {
            var c = s.critter;
            return Mathf.Round((Mathf.Lerp(c.tMin, c.tMax, 0.7f) + 1f) * 2f) * 0.5f;
        }
    }

    /// <summary>The state of an incubator, packed into the two numbers every prop has (content = who is in the eggs, count = the rest), so
    /// it is replicated and saved like any other prop.</summary>
    public struct Hatchery
    {
        public const float Min = 20f, Max = 40f;
        /// <summary>A night at the right temperature counts 3, an almost right one 2, a wrong one 1; the eggs need this many.</summary>
        public const int Ready = 6;

        /// <summary>Eggs, or young ones once they have hatched.</summary>
        public int n, kids, progress;
        public float dial;
        public bool hatched;

        public static Hatchery Of(PropRt p)
        {
            // (fresh out of the box these numbers mean something else: the dial has never been set)
            int c = p.count, d = c >> 7 & 63;
            return new Hatchery { n = d == 0 ? 0 : c & 7, kids = p.content, progress = c >> 3 & 15, dial = d == 0 ? 26f : Min + (d - 1) * 0.5f, hatched = (c >> 13 & 1) != 0 };
        }

        public int Count => n | Mathf.Min(15, progress) << 3 | Mathf.Clamp(Mathf.RoundToInt((dial - Min) * 2f), 0, 40) + 1 << 7 | (hatched ? 1 : 0) << 13;

        /// <summary>How far the thermostat is from what the eggs want, degrees (+ = too hot).</summary>
        public float Off => n == 0 || hatched ? 0f : dial - Nests.Warmth(Nests.Kid(kids, 0));
        /// <summary>0 = just right, 1 = almost, 2 = wrong.</summary>
        public int Mood => Mathf.Abs(Off) <= 1f ? 0 : Mathf.Abs(Off) <= 3f ? 1 : 2;
        public int NightsLeft => Mathf.CeilToInt((Ready - progress) / (float)(3 - Mood));
    }

    /// <summary>What a shy customer dreams of (and is afraid of).</summary>
    public static class Shy
    {
        public enum Kind : byte { Lizard, Snake, Frog, Shell, Crawly, Count }

        public static readonly string[] Names = { "a lizard", "a snake", "a frog", "a tortoise", "a creepy-crawly" };
        // (whoever turns up under a name may look like anybody)
        public static readonly string[] Who = { "Shy Robin", "Nervous Alex", "Timid Sam", "Careful Charlie", "Jumpy Jules", "Wary Kim", "Wobbly Lou", "Trembling Toni" };

        public static Kind Of(FishSpecies s)
        {
            switch (s.critter.kind)
            {
                case CritKind.Snake: return Kind.Snake;
                case CritKind.Frog: case CritKind.Skipper: return Kind.Frog;
                case CritKind.Tortoise: case CritKind.Turtle: return Kind.Shell;
                case CritKind.Spider: case CritKind.Scorpion: case CritKind.Mantis: case CritKind.Snail: case CritKind.Crab: return Kind.Crawly;
                default: return Kind.Lizard;
            }
        }

        /// <summary>What a new friend is worth to them: half as much again, and never less than $30 for the courage lesson.</summary>
        public static int Pay(int price) => Mathf.Max(price * 3 / 2, price + 30);

        /// <summary>How fast an animal has had enough of being stroked, per second.</summary>
        public static float Nerves(FishSpecies s) => s.behave == Behave.Lazy ? 0.085f
            : s.behave == Behave.Skittish ? 0.19f
            : s.behave == Behave.Biter ? 0.24f
            : s.behave == Behave.Aggressive ? 0.28f
            : 0.125f;

        public static string Temper(FishSpecies s) => s.behave == Behave.Lazy ? "calm as a cushion"
            : s.behave == Behave.Skittish ? "easily startled"
            : s.behave == Behave.Biter || s.behave == Behave.Aggressive ? "short-tempered"
            : "good-natured";
    }
}

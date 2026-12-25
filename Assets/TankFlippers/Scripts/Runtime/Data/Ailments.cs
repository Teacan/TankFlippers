using UnityEngine;

namespace TF
{
    /// <summary>What a patient on a treatment job can have (docs/VET.md): the two most common illnesses of fish, reptiles and amphibians.
    /// Goes over the network and into job offers as a number: new ones at the end.</summary>
    public enum Ailment : byte { None, Ich, FinRot, Bone, Shed, Fungus, RedLeg, Count }

    /// <summary>Who falls ill with it.</summary>
    public enum Patient : byte { Fish, Reptile, Amphibian }

    /// <summary>The list of illnesses: how to tell them apart, which remedy from the vet's case helps, and what has to change in the tank
    /// so that it doesn't come back.</summary>
    public static class Ailments
    {
        public class Def
        {
            public Ailment id;
            public Patient who;
            public PM remedy;
            /// <summary>The remedy and its colour (label, prompts, the cloud when it is given).</summary>
            public string name, brew, col;
            /// <summary>What an examination finds, why it happened, what to put right (long, and as a short order).</summary>
            public string signs, cause, fix, todo;
            /// <summary>Shown when the medicine works but the cause is still there.</summary>
            public string stuck;
            public string C => "<color=#" + col + ">";
        }

        static readonly Def[] all =
        {
            new Def { id = Ailment.None },
            new Def { id = Ailment.Ich, who = Patient.Fish, remedy = PM.VetDrops, name = "White spot disease", brew = "Blue Drops",
                col = "5fb0ff",
                signs = "White grains like salt on skin and fins. They breathe fast and rub against the decor.",
                cause = "a parasite. Its young wait in the gravel, where no medicine reaches them",
                fix = "Vacuum the gravel, or the next lot hatches.", todo = "vacuum the gravel",
                stuck = "New spots keep hatching in the gravel: vacuum it." },
            new Def { id = Ailment.FinRot, who = Patient.Fish, remedy = PM.VetJar, name = "Fin rot", brew = "Yellow Powder", col = "ffc84a",
                signs = "Frayed fins with red and milky edges. No appetite.",
                cause = "bacteria that love old, cloudy water",
                fix = "Change part of the water until it is clear.", todo = "change part of the water",
                stuck = "Cloudy water keeps feeding the rot: siphon some out, fill up fresh." },
            new Def { id = Ailment.Bone, who = Patient.Reptile, remedy = PM.VetSyringe, name = "Soft bones", brew = "Calcium + D3",
                col = "ff9a55",
                signs = "Swollen legs, trembling, too weak to climb. Vets call it metabolic bone disease.",
                cause = "too little calcium and vitamin D3. Without UV light the body can't use either",
                fix = "Replace the dead UV light.", todo = "replace the UV light",
                stuck = "No UV light, no strong bones: put in the new lamp." },
            new Def { id = Ailment.Shed, who = Patient.Reptile, remedy = PM.VetSoak, name = "Stuck shed", brew = "Shedding Soak",
                col = "6fd88c",
                signs = "Dull old skin hangs on in patches, worst on toes and tail.",
                cause = "air that is far too dry",
                fix = "Get the climate right. And never pull the skin off!", todo = "get the climate right",
                stuck = "The air is still wrong for them, the old skin won't let go." },
            new Def { id = Ailment.Fungus, who = Patient.Amphibian, remedy = PM.VetSpray, name = "Skin fungus", brew = "Antifungal Mist",
                col = "b48cff",
                signs = "Brown, fuzzy patches, and the skin peels all the time. Frogs breathe through their skin: this is serious.",
                cause = "a fungus called chytrid. It lives on in droppings and shed skin",
                fix = "Pick up everything they left behind.", todo = "pick up the droppings",
                stuck = "The fungus lives on in the droppings: pick them all up." },
            new Def { id = Ailment.RedLeg, who = Patient.Amphibian, remedy = PM.VetGel, name = "Red leg", brew = "Red Gel", col = "ff6b70",
                signs = "Red belly and legs with tiny dots. They sit around and hardly react.",
                cause = "bacteria from dirty water",
                fix = "Change part of the pool's water until it is clear.", todo = "change part of the pool's water",
                stuck = "The pool is still full of germs: siphon some out, fill up fresh." },
        };

        public static Def Get(Ailment a) => all[Mathf.Clamp((int)a, 0, all.Length - 1)];

        /// <summary>The place of a remedy in the vet's case is the number of its illness.</summary>
        public static Ailment CuredBy(PM m)
        {
            foreach (var d in all) if (d.id != Ailment.None && d.remedy == m) return d.id;
            return Ailment.None;
        }

        public static bool IsRemedy(PM m) => CuredBy(m) != Ailment.None;
        /// <summary>Things of the vet's: they go home with the vet, not with the crew.</summary>
        public static bool IsVets(PM m) => m == PM.VetCase || IsRemedy(m);

        public static Patient KindOf(FishSpecies s) => s.critter == null ? Patient.Fish
            : s.critter.amph ? Patient.Amphibian
            : Patient.Reptile;

        /// <summary>Can this animal have it at all? Crabs, spiders and snails have other worries; snakes eat whole mice (cookies) and get
        /// enough calcium; a tortoise doesn't shed in one piece.</summary>
        public static bool Fits(Ailment a, FishSpecies s)
        {
            if (a == Ailment.None || s == null || KindOf(s) != Get(a).who) return false;
            if (s.critter == null || s.critter.amph) return true;
            var k = s.critter.kind;
            if (k == CritKind.Lizard || k == CritKind.Chameleon) return true;
            return a == Ailment.Bone ? k == CritKind.Tortoise || k == CritKind.Turtle : k == CritKind.Snake;
        }

        public static string Word(Patient p, int n) => p == Patient.Fish ? "fish"
            : p == Patient.Reptile
                ? n == 1 ? "reptile" : "reptiles"
            : n == 1 ? "amphibian"
            : "amphibians";
    }
}

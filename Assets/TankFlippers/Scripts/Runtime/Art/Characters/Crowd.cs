using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Who somebody is: which figure (or which pieces and colours), what face, how they walk and stand about.</summary>
    public sealed class Person
    {
        /// <summary>A figure of its own (N_Edna …); null = put together from body, face and parts.</summary>
        public string model;
        public string body, face, pal = "";
        public string[] parts = System.Array.Empty<string>();
        /// <summary>Number of its own (the habits of two people never run in step), size.</summary>
        public int no;
        public float size = 1f;
        // ---- face: iris; how far the lids are open (-70 wide awake .. 0 sleepy); mouth and brows as in HeroArt.Face
        public string iris = "5a3a20", lip, browC, lidC;
        /// <summary>The paint of a chin that isn't skin (a shark's).</summary>
        public string jaw;
        public float lid = -46f, lidOdd, lidRoll, cross, irisA = 34f, brow = 0.011f, browIn, browOut, browUp = 0.018f;
        public int mouth;
        public bool lash;
        // ---- ways
        public Gait gait;
        public Habit habit;
        public Holds holds;
        /// <summary>The habit goes on while walking (hands in the pockets, hands folded).</summary>
        public bool keep;
        public float armOut;
        public Gesture[] idles = System.Array.Empty<Gesture>();
        // ---- the voice that goes with it (Voice.Of)
        public bool beard, old, high;
        public float belly;
        public float pale;
        /// <summary>What they can turn up as: k kid, t toddler, g grandma, o grandpa, u tourist, s student, e office, d dad, m mum, w worker, n nerd,
        /// b sporty, r just somebody, a = has a toothache.</summary>
        public string roles = "";
    }

    /// <summary>Everybody who lives in town: the ones with a name (CharLook looks 1-27) and four dozen passers-by. Every peer picks the same person
    /// for the same name and number.</summary>
    public static class Crowd
    {
        const Gesture Watch = Gesture.Watch, Scratch = Gesture.Scratch, Hips = Gesture.Hips, Cross = Gesture.Cross, Behind = Gesture.Behind,
            Chin = Gesture.Chin, Shrug = Gesture.Shrug, Look = Gesture.Look, Flex = Gesture.Flex, Kiss = Gesture.Kiss, Sip = Gesture.Sip,
            Glasses = Gesture.Glasses, Beard = Gesture.Beard, Bow = Gesture.Bow, Stretch = Gesture.Stretch, Tap = Gesture.Tap, Hop = Gesture.Hop,
            Laugh = Gesture.Laugh, Wipe = Gesture.Wipe;

        static Gesture[] G(params Gesture[] g) => g;

        /// <summary>Number = `look` in the job list, the keepers and the net.</summary>
        static readonly Person[] cast =
        {
            null,
            new Person { model = "N_Edna", iris = "5a86b8", lid = -38, brow = 0.010f, browOut = -0.2f, gait = Gait.Shuffle, habit = Habit.Clasp, keep = true, old = true,
                idles = G(Glasses, Look, Shrug, Laugh) },
            new Person { model = "N_Student", iris = "4a7a4a", lid = -12, lidOdd = 9, mouth = 2, browUp = 0.012f, gait = Gait.Slouch, holds = Holds.Mug,
                idles = G(Sip, Scratch, Sip, Shrug) },
            new Person { model = "N_Dentist", iris = "3a6a9a", lid = -58, mouth = 1, brow = 0.013f, browIn = -0.1f, gait = Gait.March, habit = Habit.Behind,
                idles = G(Chin, Wipe, Laugh, Watch) },
            new Person { model = "N_Mum", iris = "4a8a4a", lid = -40, lash = true, gait = Gait.Normal, habit = Habit.Hips, high = true, idles = G(Wipe, Watch, Shrug, Look) },
            new Person { model = "N_Chef", iris = "3a2414", lid = -30, mouth = 5, brow = 0.017f, browIn = -0.2f, browOut = 0.1f, gait = Gait.Strut, habit = Habit.Hang,
                belly = 0.4f, idles = G(Kiss, Wipe, Kiss, Hips) },
            new Person { model = "N_Lady", iris = "3a8ab0", lid = -20, lidRoll = -6, lash = true, mouth = 4, lidC = "c88aa8", brow = 0.008f, browOut = -0.1f, browUp = 0.03f,
                gait = Gait.Glide, habit = Habit.Hang, armOut = 8, high = true, idles = G(Glasses, Shrug, Chin) },
            new Person { model = "N_Kraken", iris = "48c070", lid = -74, mouth = 1, browC = "c8dce4", brow = 0.013f, browIn = -0.35f, browOut = 0.3f, irisA = 24f,
                gait = Gait.Sneak, habit = Habit.Hang, holds = Holds.Tentacle, idles = G(Laugh, Scratch, Laugh, Chin) },
            new Person { model = "N_Farmer", iris = "4a90b8", lid = -48, mouth = 1, gait = Gait.March, habit = Habit.Hips, high = true, belly = 0.3f,
                idles = G(Wipe, Look, Laugh, Stretch) },
            new Person { model = "N_Curator", iris = "6a4426", lid = -22, lash = true, mouth = 4, brow = 0.009f, browOut = 0.1f, gait = Gait.Glide, habit = Habit.Cross,
                high = true, idles = G(Glasses, Chin, Watch) },
            new Person { model = "N_Keeper", iris = "3a7a90", lid = -30, mouth = 5, browC = "ffffff", brow = 0.017f, browIn = 0.2f, gait = Gait.Float, holds = Holds.Lantern,
                beard = true, pale = 0.6f, idles = G(Look, Beard, Chin) },
            new Person { model = "N_Shark", jaw = "extra", iris = "d8a030", lid = -26, mouth = 1, brow = 0.012f, browIn = -0.3f, browOut = 0.2f, irisA = 28f, gait = Gait.Waddle,
                habit = Habit.Hang, belly = 0.7f, beard = true, idles = G(Watch, Laugh, Hips) },
            new Person { model = "N_Dave", iris = "4a7ab0", lid = -34, mouth = 1, brow = 0.016f, gait = Gait.Waddle, holds = Holds.Mug, beard = true, belly = 0.5f,
                idles = G(Sip, Laugh, Sip, Scratch, Beard) },
            new Person { model = "N_Tanaka", iris = "3a2414", lid = -26, browC = "9a9eac", brow = 0.009f, gait = Gait.Shuffle, habit = Habit.Clasp, keep = true, old = true,
                size = 0.98f, idles = G(Bow, Look, Wipe) },
            new Person { model = "N_Ranger", iris = "4a7a5a", lid = -36, mouth = 5, brow = 0.017f, browIn = -0.2f, browOut = 0.1f, gait = Gait.Cowboy, habit = Habit.Hips,
                beard = true, idles = G(Look, Flex, Beard, Tap) },
            new Person { model = "N_Police", iris = "3a2414", lid = -20, mouth = 5, brow = 0.014f, browIn = -0.1f, gait = Gait.Cowboy, holds = Holds.Snack, belly = 0.5f,
                idles = G(Sip, Look, Sip, Tap) },
            new Person { model = "N_Butler", iris = "5a6a7a", lid = -8, mouth = 7, brow = 0.011f, browOut = -0.1f, browUp = 0.03f, gait = Gait.Glide, habit = Habit.Behind,
                keep = true, idles = G(Bow, Watch, Glasses) },
            new Person { model = "N_Baroness", iris = "a03050", lid = -14, lidRoll = -7, lash = true, mouth = 4, lidC = "9a78b8", brow = 0.009f, browIn = -0.3f, browOut = 0.4f,
                gait = Gait.Glide, habit = Habit.Clasp, keep = true, high = true, idles = G(Chin, Laugh, Shrug) },
            new Person { model = "N_Moss", iris = "6a8a3a", lid = -40, mouth = 1, browC = "4a6a34", brow = 0.017f, gait = Gait.Cowboy, habit = Habit.Hips, beard = true,
                belly = 0.3f, idles = G(Look, Beard, Wipe, Laugh) },
            new Person { model = "N_Director", iris = "4a3020", lid = -38, lash = true, brow = 0.010f, gait = Gait.March, habit = Habit.Cross, high = true,
                idles = G(Watch, Chin, Tap) },
            // 20 Reef & Ripple, 21 and 22 Sparky's, 23 and 24 Glass Act, 25 Scales & Tails, 26 and 27 Dr. Molar's practice
            new Person { model = "N_Marina", iris = "3a2414", lid = -56, lash = true, mouth = 1, gait = Gait.Bouncy, habit = Habit.Hang, high = true, idles = G(Hop, Stretch, Look, Hips) },
            new Person { model = "N_Sparky", iris = "4a90c8", lid = -76, mouth = 6, brow = 0.014f, browIn = 0.3f, browOut = -0.1f, irisA = 26f, cross = 5, gait = Gait.Bouncy,
                idles = G(Scratch, Hop, Wipe, Shrug) },
            new Person { model = "N_Volta", iris = "8a5ae0", lid = -16, lash = true, mouth = 2, lidC = "48b8c8", gait = Gait.Slouch, habit = Habit.Cross, high = true, idles = G(Tap, Shrug, Stretch) },
            new Person { model = "N_Crystal", iris = "58a8d8", lid = -24, lash = true, mouth = 4, lidC = "a8c8e8", browC = "8cb8cc", brow = 0.008f, browOut = 0.15f, gait = Gait.Glide,
                habit = Habit.Clasp, armOut = 8, high = true, idles = G(Glasses, Chin, Shrug) },
            new Person { model = "N_Bruno", iris = "5a7a3a", lid = -26, mouth = 0, brow = 0.017f, browIn = -0.25f, browOut = 0.1f, gait = Gait.Strut, habit = Habit.Hang, beard = true,
                belly = 0.4f, idles = G(Flex, Wipe, Beard, Hips) },
            new Person { model = "N_Juno", iris = "5a8a3a", lid = -60, lash = true, mouth = 1, gait = Gait.Bouncy, habit = Habit.Hips, high = true, idles = G(Glasses, Look, Hop, Chin) },
            new Person { model = "N_Desk", iris = "4a6a9a", lid = -8, lidOdd = 6, lash = true, mouth = 4, lidC = "b878a0", brow = 0.009f, browUp = 0.026f, gait = Gait.Strut, high = true,
                idles = G(Glasses, Watch, Shrug) },
            new Person { model = "N_Nurse", iris = "3a2414", lid = -66, mouth = 5, brow = 0.013f, browIn = -0.35f, browOut = 0.15f, gait = Gait.March, habit = Habit.Clasp,
                idles = G(Look, Wipe, Tap) },
            // 28 Captain Roe of the Reef Nursery
            new Person { model = "N_Keeper", iris = "3a7a90", lid = -36, mouth = 1, browC = "ffffff", brow = 0.017f, browIn = -0.1f, gait = Gait.Waddle, holds = Holds.Mug,
                beard = true, idles = G(Sip, Look, Beard, Laugh) },
        };

        public static int Looks => cast.Length - 1;

        // ------------------------------------------------------------------ passers-by
        /// <summary>One line each: body, face and pieces (h: hair, c: hat, w: beard, g: glasses; +lash; s: size), colours, eyes, mouth and lids, what
        /// they turn up as.</summary>
        static Person C(string roles, string looks, string pal, string iris, int mouth = 0, float lid = -44f, float brow = 0.011f, float browIn = 0f,
            float browOut = 0f)
        {
            var p = new Person { roles = roles, pal = pal, iris = iris, mouth = mouth, lid = lid, brow = brow, browIn = browIn, browOut = browOut };
            var parts = new List<string>();
            foreach (var s in looks.Split(' '))
            {
                if (s == "+lash") p.lash = p.high = true;
                else if (s.StartsWith("s:")) p.size = float.Parse(s.Substring(2));
                else if (s.Length > 2 && s[1] == ':') parts.Add(char.ToUpperInvariant(s[0]) + "_" + s.Substring(2));
                else if (p.body == null) p.body = s;
                else p.face = s;
            }
            p.parts = parts.ToArray();
            foreach (var s in parts) p.beard |= s == "W_Full" || s == "W_Walrus";
            Ways(p);
            return p;
        }

        /// <summary>What a body does comes with its clothes.</summary>
        static void Ways(Person p)
        {
            void Set(Gait g, Habit h, params Gesture[] i) { p.gait = g; p.habit = h; p.idles = i; }
            switch (p.body)
            {
                case "Stripes": Set(Gait.Bouncy, Habit.Hang, Look, Hips, Scratch, Stretch); break;
                case "Hoodie": Set(Gait.Slouch, Habit.Pockets, Scratch, Shrug, Tap); p.keep = true; break;
                case "Dress": Set(Gait.Bouncy, Habit.Hang, Look, Hips, Hop); p.armOut = 6; break;
                case "Dad": Set(Gait.Waddle, Habit.Hips, Laugh, Scratch, Watch, Stretch); p.belly = 0.4f; break;
                case "Office": Set(Gait.March, Habit.Hang, Watch, Chin, Cross, Watch); break;
                case "Puffer": Set(Gait.Waddle, Habit.Hang, Tap, Look, Shrug); break;
                case "Tourist": Set(Gait.Strut, Habit.Hips, Look, Wipe, Look, Chin); p.belly = 0.3f; break;
                case "Kid": Set(Gait.Bouncy, Habit.Hang, Hop, Look, Scratch, Hop); p.high = true; break;
                case "Toddler": Set(Gait.Waddle, Habit.Hang, Hop, Shrug, Hop); p.high = true; p.armOut = 18; break;
                case "Granny": Set(Gait.Shuffle, Habit.Hang, Look, Glasses, Shrug); p.holds = Holds.Bag; p.old = true; break;
                case "Grandpa": Set(Gait.Shuffle, Habit.Hang, Chin, Look, Laugh); p.holds = Holds.Stick; break;
                case "Gym": Set(Gait.Jog, Habit.Hang, Flex, Stretch, Hop, Flex); break;
                case "Rain": Set(Gait.Bouncy, Habit.Hang, Look, Hop, Shrug); p.armOut = 6; break;
                case "Work": Set(Gait.Cowboy, Habit.Hips, Wipe, Scratch, Chin, Watch); p.belly = 0.3f; break;
                case "Coat": Set(Gait.Glide, Habit.Pockets, Watch, Chin, Look); break;
                default: Set(Gait.Normal, Habit.Hang, Scratch, Watch, Cross, Look, Shrug); break;
            }
        }

        static readonly Person[] town =
        {
            // ---- T-shirts, stripes, hoodies
            C("r", "Tee Ball h:Part", "top=f0643c top2=fbeccc accent=fbeccc bottom=3c5c8c bottom2=6c8cb8 shoe=f2c23c hair=4a2c20 skin=e8b088", "3a2414", 1),
            C("rs", "Tee Long h:Curls g:Round w:Goatee", "top=48a890 top2=f4ecd4 accent=f4ecd4 bottom=5c4c44 bottom2=7c6c60 shoe=f4ecd4 sole=48a890 hair=2a2026 beard=2a2026 skin=c48c60 gold=2a2630",
                "4a7a4a", 0, -24),
            C("rn", "Tee Fine h:Bob g:Square +lash", "top=8c6cc8 top2=f0e4fa accent=f8d048 bottom=3c3c54 bottom2=585878 shoe=f8d048 hair=d8d0e8 skin=f6d4b8 dark=6a4a9a", "7a5ac0", 2, -20),
            C("rm", "Tee Round h:Afro +lash s:0.97", "top=f8c040 top2=e8543c accent=e8543c bottom=4c7c9c bottom2=6c9cbc shoe=e8543c hair=2c2024 skin=74482f", "3a2414", 1, -50),
            C("r", "Tee Wide h:Bald w:Full s:1.03", "top=58708c top2=f2c23c accent=f2c23c bottom=c8a878 bottom2=a88c60 shoe=6a4a34 hair=c4682c beard=c4682c skin=f4c8a8", "4a86b8", 0, -30, 0.016f,
                -0.1f),
            C("rm", "Stripes Fine h:Pony g:Round +lash", "top=f4ead8 top2=d84c5c bottom=4a6a94 bottom2=7898bc shoe=d84c5c hair=d87c34 skin=f6d0b0 extra=3c4c6c", "4a8a5a", 0, -48),
            C("rs", "Stripes Ball h:Messy", "top=fbe8b0 top2=3c7cb8 bottom=d86c48 bottom2=b85434 shoe=3c7cb8 hair=c89040 skin=f2c49c extra=3c7cb8", "3a78b8", 2, -34),
            C("r", "Stripes Round h:Bun +lash", "top=f0f0ea top2=3aa884 bottom=f0b43c bottom2=cc9028 shoe=3aa884 hair=3a2a2c skin=a86c48 extra=e8604c", "4a3020", 1, -52),
            C("s", "Hoodie Wide h:Bowl c:Phones", "top=6cb87c top2=54a068 accent=f2efe0 bottom=4a4a5c shoe=f0f0f0 sole=6cb87c hair=241c20 skin=8c5a3c hat=e8504c", "3a2414", 0, -14),
            C("s", "Hoodie Long h:Mohawk w:Goatee", "top=3c3c50 top2=2c2c3c accent=e84c8c bottom=5c5c74 bottom2=44445c shoe=e84c8c sole=f0f0f0 hair=e84c8c hair2=4c2c44 beard=4c2c44 skin=f0c8a8",
                "7a5a9a", 7, -10, 0.013f, -0.2f),
            C("sr", "Hoodie Round h:Long +lash", "top=f28c9c top2=d86c80 accent=fff2e4 bottom=5078a4 bottom2=3c6088 shoe=fff2e4 sole=f28c9c hair=7a3c28 skin=f4cca8", "4a7a4a", 0, -36),
            C("sn", "Hoodie Drop h:Quiff g:Square", "top=f2a03c top2=d4842c accent=2c3444 bottom=2c3444 bottom2=1e2634 shoe=f0f0f0 sole=f2a03c hair=1e1a22 skin=e0b080 dark=1e1a22", "3a2414", 6, -56),
            C("s", "Hoodie Ball h:Under c:Beanie", "top=7c94b0 top2=5c7490 accent=f8d048 bottom=3c3440 bottom2=2c2430 shoe=8c5c3c hat=f8d048 hat2=e0a828 hair=a86838 skin=f0bc94", "4a7ab0", 2, -8),
            // ---- dresses, coats, rain
            C("rm", "Dress Round h:Afro +lash", "top=f8c03c top2=fdf4dc accent=e8604c shoe=e8604c hair=6c3a24 skin=b87850", "4a3020", 0, -52),
            C("rm", "Dress Fine h:Long +lash", "top=4cb4c4 top2=f4faf0 accent=f0f0e0 shoe=f0f0e0 hair=e8c468 skin=f8d8bc lips=d85c6c", "4a96c8", 0, -44),
            C("r", "Dress Ball h:Bun +lash c:Sun", "top=e86c84 top2=fbe4d8 accent=6cb464 shoe=6cb464 hair=2c2228 skin=d89c6c hat=f0dca0 hat2=e86c84", "3a2414", 1, -40),
            C("re", "Coat Fine h:Long +lash", "top=d8bc90 top2=b89868 accent=d84c5c extra2=7c5438 bottom=3c3444 shoe=9c3c44 hair=5c2c24 skin=fad8bc lips=d84c5c", "4a7a5a", 4, -26),
            C("re", "Coat Long h:Part g:Round s:1.03", "top=4c5c74 top2=3a4a60 accent=c88c3c extra2=2c2430 bottom=2c2c38 shoe=3a2a24 hair=8c8c98 skin=f0c8a8 gold=2a2630", "5a7a9a", 7, -18, 0.013f),
            C("r", "Coat Wide h:Underlong c:Bucket +lash", "top=6c8c5c top2=547044 accent=f4d060 extra2=5c4030 bottom=5c4438 shoe=5c4030 hair=b8502c hat=f4d060 hat2=d8a838 skin=f4ccac", "4a8a4a", 0,
                -42),
            C("r", "Rain Round h:Bob +lash", "top=f8c830 top2=e0a818 accent=f8f0dc bottom=4a6a94 shoe=e8504c sole=b83434 hair=3c2c48 skin=f8dcc4", "5a4a9a", 1, -54),
            C("r", "Rain Drop h:Under c:Bucket w:Tash", "top=e8604c top2=c84c3c accent=fbf0dc bottom=3c4c5c shoe=3c4c5c sole=2a343e hair=5c4030 beard=5c4030 hat=e8604c hat2=c84c3c skin=e8b48c",
                "4a6a8a", 5, -30, 0.015f),
            // ---- dads, offices, puffer jackets
            C("dr", "Dad Drop h:Bald w:Tash", "top=5cb0c8 top2=f6f0e0 bottom=c8b088 bottom2=a89068 accent=e8604c shoe=6a4a34 sole=4a3426 hair=8a8078 beard=8a8078 skin=f0bc98", "4a7ab0", 5, -34,
                0.014f),
            C("d", "Dad Wide h:Curls", "top=78a850 top2=f4f0d8 bottom=7c6048 bottom2=644c38 accent=f0c040 shoe=f0f0ea sole=78a850 hair=3c2820 skin=c88c60", "3a2414", 1, -40, 0.015f),
            C("dw", "Dad Ball h:Under c:Cap w:Full s:1.02", "top=c85048 top2=f4e4c8 bottom=4c5c70 bottom2=3c4a5c accent=f4e4c8 shoe=4a3428 hat=4c5c70 hat2=f4e4c8 hair=6c4028 beard=6c4028 skin=f0b890",
                "4a7a5a", 0, -30, 0.016f),
            C("dn", "Dad Long h:Part g:Square", "top=f0c860 top2=5c7ca4 bottom=6a6a7c bottom2=54546a accent=5c7ca4 shoe=6a4a34 hair=b0a8a0 skin=f6d0b4 dark=3a3444", "5a8ab0", 6, -50),
            C("e", "Office Long h:Quiff g:Square", "top=d0e4f4 accent=c84858 bottom=4a5468 bottom2=3c4658 shoe=4a3428 sole=2c2020 extra=48a0d0 extra2=b08c5c hair=2c2420 skin=d8a078", "3a2414", 7,
                -24),
            C("e", "Office Fine h:Bun g:Half +lash", "top=f8e0e4 accent=4c8c9c bottom=5c4c74 bottom2=4a3c60 shoe=4c8c9c sole=34646f extra=f0c040 extra2=8c5c44 hair=8c3c34 skin=f6d0b4 lips=c84c5c",
                "4a7a6a", 4, -20),
            C("e", "Office Drop h:Bald w:Walrus", "top=f4f0dc accent=3c7c5c bottom=7c6c5c bottom2=64564a shoe=3c2c24 sole=241a16 extra=e8604c extra2=6c4c38 hair=e4e4ec beard=e4e4ec skin=f0b89c",
                "5a7a9a", 5, -20, 0.018f, -0.1f),
            C("er", "Office Round h:Afro s:0.98", "top=c8ecd8 accent=e88c34 bottom=3c4860 bottom2=2e3a50 shoe=5c3c2c sole=3a261c extra=f4d050 extra2=a87850 hair=1e181c skin=5c3824", "3a2414", 1, -48),
            C("r", "Puffer Kid h:Underlong c:Beanie +lash", "top=e85c8c top2=b83c68 bottom=38405c accent=f8d048 shoe=6a4a38 hat=3ca8a8 hat2=f4f0e0 hair=e8b04c skin=f8d8bc", "4a96c0", 0, -50),
            C("r", "Puffer Wide h:Under c:Beanie w:Full", "top=3c8cb8 top2=2c6c94 bottom=4c443c accent=f0ece0 shoe=8c5c38 hat=e8742c hat2=c85c1c hair=3a2820 beard=3a2820 skin=dca078", "3a2414", 0,
                -32, 0.016f),
            C("rm", "Puffer Ball h:Pony +lash", "top=8cc05c top2=6c9c44 bottom=3c3c4c accent=f8f0e0 shoe=e8e4dc sole=8cc05c hair=1e1a20 skin=a46844", "3a2414", 1, -46),
            // ---- on holiday, on a building site, at the gym
            C("u", "Tourist Ball h:Under c:Sun g:Sun", "top=2c9c8c accent=f8604c top2=f8d048 extra=fbf4e0 bottom=e0c898 bottom2=c8ac78 shoe=7a5438 sole=5a3c28 hair=c88444 skin=f4a888 blush=e8604c " +
                "nose=e8705c hat=f0dca0 hat2=e8604c", "4a8ab0", 1),
            C("u", "Tourist Wide h:Under c:Bucket w:Tash", "top=f0944c accent=fbf0d0 top2=3c94a8 extra=f8d860 bottom=6c8c5c bottom2=547048 shoe=5c4434 sole=3a2a20 hair=6a4a30 beard=6a4a30 " +
                "skin=f0b08c hat=e8dcc0 hat2=c8b890", "4a7a4a", 5, -52, 0.015f),
            C("u", "Tourist Round h:Bob g:Sun +lash", "top=e85c78 accent=fbe48c top2=5cc4b8 extra=ffffff bottom=f4ecdc bottom2=dcd0b8 shoe=c88c4c sole=8c5c34 hair=f0d088 skin=f8c4a4 dark=e8504c",
                "4a96c0", 1),
            C("u", "Tourist Long h:Curls g:Round", "top=5c74c8 accent=f8d058 top2=f08c9c extra=ccf0f4 bottom=b89c74 bottom2=9c8260 shoe=6c4c38 sole=443024 hair=8c8480 skin=e8a884 gold=f2bc3c",
                "3a2414", 0, -58),
            C("w", "Work Drop h:Under w:Full c:Cap", "top=c84c44 top2=f4e4c8 bottom=4c6c94 bottom2=3c5a80 accent=f8d048 extra2=8c5c38 shoe=7c5438 sole=3c2c24 hair=7c4c2c beard=7c4c2c hat=f8b030 " +
                "hat2=d88c18 skin=e8ac84", "4a7ab0", 0, -36, 0.016f),
            C("w", "Work Round h:Pony +lash", "top=5c9c74 top2=f0ecd4 bottom=6c5c50 bottom2=564840 accent=f8d048 extra2=a8683c shoe=c88c3c sole=3c2c24 hair=c8783c skin=f4c8a4", "4a8a5a", 1, -44),
            C("w", "Work Wide h:Bald w:Tash g:Square", "top=e8a03c top2=4c5464 bottom=4c5464 bottom2=3c4454 accent=f4f0e0 extra2=6c4c34 shoe=3c342c sole=241e1a hair=2a2024 beard=2a2024 " +
                "skin=8c5c3c dark=2a2024", "3a2414", 5, -26, 0.015f),
            C("b", "Gym Wide h:Messy c:Sweat", "top=f8d048 bottom=2c3448 bottom2=f8d048 accent=2c3448 shoe=f0f0f0 sole=e8504c hat=e8504c hair=d8a850 skin=d89060", "4a86b8", 1, -40, 0.013f, -0.2f),
            C("b", "Gym Long h:Bald w:Full", "top=e84c5c bottom=3c3c44 bottom2=e84c5c accent=f8f0e0 shoe=2c2c34 sole=f8d048 hair=1e181a beard=1e181a skin=6c4229", "3a2414", 0, -28, 0.016f, -0.25f),
            // ---- the old and the small
            C("g", "Granny Old h:Curlers g:Half +lash", "top=b494cc top2=f8f0ec accent=e8d4f4 bottom=7c5c74 bottom2=98748c shoe=8c4c54 sole=f0d8d8 sock=e0c8b4 hair=e4e4ec skin=f4d0b8 gold=e8c058",
                "5a7ab0", 0, -28, 0.009f),
            C("g", "Granny Round h:Granny", "top=5c9cb4 top2=fbf4e4 accent=f0c050 bottom=c86c5c bottom2=a85448 shoe=4c5c74 sole=e8e0d0 sock=e8d0bc hair=d8d4e0 skin=e8b890", "4a3020", 1, -40, 0.010f),
            C("g", "Granny Fine h:Bun g:Round", "top=88a868 top2=f8f0dc accent=e87c8c bottom=6c5444 bottom2=846a58 shoe=6c3c34 sole=e4d4c0 sock=c89c78 hair=c8c4cc skin=8c5c40 gold=e8504c", "3a2414",
                7, -20, 0.010f),
            C("o", "Grandpa Old h:Under w:Walrus c:Flat", "top=f4ecd8 top2=b8a888 bottom=8c7858 accent=b83c3c shoe=6c4c3c sole=d8c0a0 hair=dcdce0 beard=dcdce0 skin=ecc0a0 hat=7c7464 hat2=645c50",
                "5a7a9a", 5, -20, 0.018f),
            C("o", "Grandpa Long h:Bald g:Half", "top=c8dcec top2=88a4bc bottom=5c6474 accent=4c8c5c shoe=4c3c34 sole=c8b8a0 hair=e8e8ee skin=f4ccb0 gold=c8c8d0", "4a7a6a", 0, -30, 0.016f),
            C("k", "Kid Kid h:Under c:Propeller", "top=f8f0dc top2=4ca0d8 bottom=e8703c bottom2=c85828 extra=6cc060 accent=f8d048 shoe=4ca0d8 hair=a85c2c skin=f4c8a4 hat=4ca0d8 hat2=f8d048", "4a7ab0",
                1, -58),
            C("k", "Kid Round h:Tails +lash", "top=fbe4ec top2=e8648c bottom=5c7cb4 bottom2=4a689c extra=f8c848 accent=6cc4b4 shoe=e8648c hair=8c4c24 skin=f4c8a4 hat=8cc8b0", "4a8a5a", 0, -56),
            C("k", "Kid Ball h:Bowl g:Round", "top=f0f0dc top2=58b070 bottom=4c4c60 bottom2=3c3c4e extra=e8604c accent=58b070 shoe=f0a03c hair=1e1a22 skin=e8bc88 gold=3c6cb4", "3a2414", 6, -60),
            C("k", "Kid Wide h:Curls s:1.04", "top=f8d870 top2=e8543c bottom=3c7c94 bottom2=2e647a extra=4c5ca8 accent=e8543c shoe=f4f0e4 hair=241a1c skin=6c432c", "3a2414", 2, -46),
            C("t", "Toddler Kid c:Dino", "top=6cc070 top2=e0f0b0 accent=f89048 skin=9c6844 hair=2c2020", "3a2414", 0, -62),
            C("t", "Toddler Round c:Dino", "top=f08cb0 top2=fbe4ec accent=8c6cc8 skin=f8d4b8 hair=c88c4c", "4a8ab8", 1, -62),
            // ---- a sore tooth (Dr. Molar's waiting room and chair)
            C("a", "Dad Wide h:Curls c:Ache", "top=6c94c4 top2=f4ecd8 bottom=6c5c50 bottom2=584a40 accent=f0b040 shoe=5c4030 hair=3c2820 skin=d89c70 hat=f8f4ec hat2=e8e0d4", "3a2414", 6, -40, 0.013f,
                0.4f, -0.3f),
            C("a", "Granny Round h:Granny c:Ache", "top=d87c8c top2=fbf0e4 accent=f0d070 bottom=5c6c84 bottom2=76869c shoe=5c3c44 sole=e8d8d0 sock=e0c8b4 hair=e0dce8 skin=f4d0b4 hat=fbf7ee " +
                "hat2=ece4d8", "5a7ab0", 6, -36, 0.010f, 0.4f, -0.3f),
            C("a", "Office Fine h:Messy c:Ache", "top=f0f0e4 accent=7c5cb8 bottom=4c5468 bottom2=3c4458 shoe=3c2c24 sole=241a16 extra=f0c040 extra2=8c6444 hair=c46c34 skin=f8d4b8 hat=f8f4ec " +
                "hat2=e8e0d4", "4a8a5a", 6, -50, 0.011f, 0.5f, -0.3f),
            C("a", "Tee Long h:Part c:Ache", "top=f2a83c top2=fbf4e0 accent=fbf4e0 bottom=4c6c94 bottom2=6c8cb4 shoe=e8604c hair=6c3c28 skin=e8b48c hat=f8f4ec hat2=e8e0d4", "4a7ab0", 6, -66, 0.012f,
                0.6f, -0.3f),
        };

        /// <summary>How many passers-by there are (the last four, with a sore tooth, don't walk about in town).</summary>
        public const int Sore = 4;
        public static int Count => town.Length;

        static Crowd()
        {
            for (int i = 1; i < cast.Length; i++) cast[i].no = i;
            for (int i = 0; i < town.Length; i++) town[i].no = 100 + i;
        }

        public static Person Named(int look) => cast[Mathf.Clamp(look, 1, cast.Length - 1)];
        public static Person Citizen(int i) => town[Mathf.Clamp(i, 0, town.Length - 1)];

        /// <summary>What the names over the heads of shoppers and visitors mean.</summary>
        static string Role(string name)
        {
            switch (name)
            {
                case "Tourist": case "Photographer": case "Day Tripper": return "u";
                case "School Kid": case "Curious Kid": case "Snack Scout": return "k";
                case "Toddler": return "t";
                case "Grandpa": return "o";
                case "Grandma": case "Bargain Hunter": return "g";
                case "Student": return "s";
                case "Teacher": case "Collector": return "e";
                case "Biology Nerd": case "Aquarist": case "Hobbyist": return "n";
                case "Guppy Mum": return "m";
                case "Fish Dad": case "DIY Dad": return "d";
                case "Handy Hank": case "Tinkerer": case "Gear Head": return "w";
                case "Betta Boss": return "b";
                default: return "r";
            }
        }

        static readonly Dictionary<string, List<int>> byRole = new Dictionary<string, List<int>>();

        /// <summary>The same person for the same name and number on every PC.</summary>
        public static Person Pick(string name, int id)
        {
            string role = Role(name);
            if (!byRole.TryGetValue(role, out var l))
            {
                byRole[role] = l = new List<int>();
                for (int i = 0; i < town.Length; i++) if (town[i].roles.Contains(role)) l.Add(i);
            }
            return town[l[(int)((uint)(id * 7) % (uint)l.Count)]];
        }

        /// <summary>The n-th walker in town: all of them different.</summary>
        public static Person Walker(int n) => town[n * 17 % (town.Length - Sore)];
        /// <summary>The n-th patient.</summary>
        public static Person Patient(int n) => town[town.Length - Sore + n % Sore];
    }
}

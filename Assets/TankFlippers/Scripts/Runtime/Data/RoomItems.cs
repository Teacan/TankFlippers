using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>How a piece of room decoration is put up.</summary>
    public enum Mount : byte { Floor, Rug, Wall, Ceiling }

    /// <summary>What goes round a picture (<see cref="PictureArt"/>).</summary>
    public enum Frame : byte { Gilt, Wood, Black, White, Poster, Tape, Enamel, Bare }

    /// <summary>One piece of room decoration for your own shop (AquaMart, Interior). Pictures and rugs come from the sheet
    /// `Resources/Art/Pictures`, everything else is a Blender model with the enum's name.</summary>
    public class RoomItem
    {
        public PM m;
        public Mount mount;
        /// <summary>Which page of the Interior tab: 0 paintings, 1 posters, 2 wall, 3 floor, 4 rugs, 5 ceiling.</summary>
        public byte page;
        public string name, desc;
        public int price, level, charm, id;
        // pictures: the longer way up in metres, and the frame
        public float h;
        public Frame frame;
    }

    /// <summary>The catalogue of room decoration. Saved by item id: new pieces go at the END of <see cref="Fill"/>.</summary>
    public static class RoomItems
    {
        public static readonly List<RoomItem> All = new List<RoomItem>();
        static readonly Dictionary<PM, RoomItem> byModel = new Dictionary<PM, RoomItem>();
        public static readonly string[] Pages = { "Art", "Posters", "Wall", "Floor", "Rugs", "Ceiling" };

        /// <summary>Longest side of a piece while it is carried: it comes shrink-wrapped and pops up when you put it down.</summary>
        const float Packed = 0.46f;

        public static bool Is(PM m) => m >= PM.QBubble && m <= PM.A_Crayon;
        public static bool IsPicture(PM m) => m >= PM.A_Barnaby && m <= PM.A_Crayon;
        public static bool IsRug(PM m) => m >= PM.R_Persian && m <= PM.R_Mat;
        public static RoomItem Get(PM m)
        {
            if (All.Count == 0) Fill();
            return byModel.TryGetValue(m, out var r) ? r : null;
        }

        /// <summary>It hangs or stands where it belongs (not in somebody's hands or lying about).</summary>
        public static bool IsUp(PropRt p) => p.count == 1 && Is(p.def.model);

        /// <summary>How big it is while it is carried.</summary>
        public static float PackScale(PM m)
        {
            if (IsRug(m)) return 1f; // (rolled up: PictureArt.Roll)
            var s = PropArt.Get(m).bounds.size;
            return Mathf.Min(1f, Packed / Mathf.Max(0.01f, Mathf.Max(s.x, Mathf.Max(s.y, s.z))));
        }

        /// <summary>The scale of a prop as it is now: full size, or small in somebody's hands.</summary>
        public static float ScaleOf(PropRt p) => Is(p.def.model) && p.count != 1 ? PackScale(p.def.model) : p.def.scale;

        static void Add(PM m, Mount mount, byte page, string name, int price, int level, int charm, string desc)
        {
            var r = new RoomItem { m = m, mount = mount, page = page, name = name, price = price, level = level, charm = charm, desc = desc };
            All.Add(r);
            byModel[m] = r;
        }

        static void Pic(PM m, float h, Frame f, string name, int price, int level, int charm, string desc)
        {
            Add(m, Mount.Wall, (byte)(f == Frame.Gilt || f == Frame.Wood || f == Frame.White ? 0 : 1), name, price, level, charm, desc);
            byModel[m].h = h;
            byModel[m].frame = f;
        }

        public static void Fill()
        {
            if (All.Count > 0) return;
            // ---------------- standing on the floor
            Add(PM.QBubble, Mount.Floor, 3, "Bubble Column", 140, 2, 4, "A tall lamp full of bubbles. Two fish live on it. Not in it. Long story.");
            Add(PM.QSurf, Mount.Floor, 3, "Surfboard", 85, 1, 3, "Never been wet. Neither has its owner.");
            Add(PM.QHelmet, Mount.Floor, 3, "Diving Helmet", 260, 5, 6, "Solid brass, 1911. Somebody is still in there. [E] says hello.");
            Add(PM.QArcade, Mount.Floor, 3, "Tank Invaders", 520, 6, 8, "One coin, three lives, no mercy. [E] plays a round.");
            Add(PM.QGlobe, Mount.Floor, 3, "Sea Globe", 120, 3, 4, "A globe that got the important part right: water. [E] gives it a spin.");
            Add(PM.QAnchor, Mount.Floor, 3, "Retired Anchor", 160, 4, 4, "Held a ferry for forty years. Now holds the room together.");
            Add(PM.QPuffbag, Mount.Floor, 3, "Puffer Beanbag", 95, 2, 4, "The spikes are soft. The stare isn't. [E] gives it a squeeze.");
            Add(PM.QPalm, Mount.Floor, 3, "Parlour Palm", 45, 0, 2, "Needs light, water and compliments.");
            Add(PM.QMonstera, Mount.Floor, 3, "Monstera", 35, 0, 2, "It was here before you and it will be here after.");
            Add(PM.QCactus, Mount.Floor, 3, "Señor Cactus", 60, 1, 3, "Waves at everybody. Hugs nobody.");
            Add(PM.QCoats, Mount.Floor, 3, "Coat Stand", 70, 1, 3, "Comes with a raincoat, an umbrella and a hat nobody admits to owning.");
            Add(PM.QGrandClock, Mount.Floor, 3, "Grandfather Clock", 380, 5, 6, "Shows the real time, which is always later than you think.");
            Add(PM.QVase, Mount.Floor, 3, "Tall Fish Vase", 110, 3, 3, "Hand-painted. By a hand that likes fish.");
            Add(PM.QFeeder, Mount.Floor, 3, "Food Pellet Machine", 90, 2, 3, "One coin, one handful of fish food. Children know what it tastes like. [E] turns the crank.");
            Add(PM.QCutout, Mount.Floor, 3, "Photo Board", 130, 2, 5, "Put your face through the hole and ride the goldfish. [K] takes the picture.");
            Add(PM.QNeptune, Mount.Floor, 3, "Neptune with Mop", 900, 9, 10, "Marble. Somebody borrowed his trident, so he makes do.");
            Add(PM.QFlamingo, Mount.Floor, 3, "Glowing Flamingo", 75, 2, 3, "Plastic, pink and proud of both.");
            // ---------------- on the wall
            Add(PM.QBass, Mount.Wall, 2, "Singing Bass", 65, 1, 4, "[E] and he sings. [E] again and he sings again. There is no off.");
            Add(PM.QFishClock, Mount.Wall, 2, "Fish Clock", 40, 0, 2, "Runs on the real time and a very small battery.");
            Add(PM.QLifeRing, Mount.Wall, 2, "Life Ring", 30, 0, 2, "For when a customer falls into the discount tank.");
            Add(PM.QOars, Mount.Wall, 2, "Crossed Oars", 55, 1, 3, "All that's left of a boat called FISHY. Don't ask.");
            Add(PM.QPorthole, Mount.Wall, 2, "Porthole", 120, 3, 4, "There is a car park behind this wall. And yet.");
            Add(PM.QNet, Mount.Wall, 2, "Fishing Net", 60, 1, 3, "With floats, starfish and one fish that was only visiting.");
            Add(PM.QFlags, Mount.Wall, 2, "Signal Flags", 35, 0, 2, "They spell FISH, or \"I am on fire and have dangerous cargo\".");
            Add(PM.QLights, Mount.Wall, 2, "Fish Lights", 50, 1, 3, "Seven little lanterns shaped like fish. One of them is your favourite already.");
            Add(PM.QNeonFish, Mount.Wall, 2, "Neon Fish", 150, 3, 5, "Hums a little. So would you, at 4000 volts.");
            Add(PM.QNeonWave, Mount.Wall, 2, "Neon Wave", 150, 4, 5, "Surf's up. All night. Every night.");
            Add(PM.QTrinkets, Mount.Wall, 2, "Trinket Shelf", 70, 1, 3, "A ship in a bottle, a duck, a cup for third place, and a shell that says psst.");
            Add(PM.QBooks, Mount.Wall, 2, "Bookshelf", 60, 1, 3, "Contains \"Fish: Why\" in three volumes.");
            Add(PM.QShells, Mount.Wall, 2, "Shell Collection", 80, 2, 3, "Six shells, six labels, none of them right.");
            Add(PM.QCork, Mount.Wall, 2, "Notice Board", 25, 0, 1, "Somebody connected everything with red string. It leads to a fish.");
            Add(PM.QHooks, Mount.Wall, 2, "Diver's Hooks", 45, 1, 2, "Towel, fins, mask, snorkel, whistle. The diver is out.");
            Add(PM.QPlates, Mount.Wall, 2, "Souvenir Plates", 50, 2, 3, "From three holidays, all of them near water.");
            Add(PM.QCuckoo, Mount.Wall, 2, "Cuckoo Clock", 110, 3, 4, "The cuckoo is on holiday. The fish does what it can. [E] calls it.");
            Add(PM.QSconce, Mount.Wall, 2, "Scallop Lamp", 40, 1, 2, "Warm light in a shell. Romantic, for a pet shop.");
            Add(PM.QFern, Mount.Wall, 2, "Hanging Fern", 30, 0, 2, "Drips on people it doesn't like.");
            Add(PM.QSwordfish, Mount.Wall, 2, "Swordfish in a Bow Tie", 320, 6, 7, "He dressed up for this.");
            Add(PM.QShield, Mount.Wall, 2, "Coat of Arms", 240, 7, 6, "A fish, a sponge, two plungers. Nobility is a state of mind.");
            // ---------------- from the ceiling
            Add(PM.QMobile, Mount.Ceiling, 5, "Fish Mobile", 65, 1, 4, "Seven fish that never need feeding.");
            Add(PM.QWhale, Mount.Ceiling, 5, "Whale Skeleton", 1200, 10, 12, "Three metres of whale. She seems happy about it.");
            Add(PM.QShip, Mount.Ceiling, 5, "Votive Ship", 280, 6, 6, "Hangs there for luck. Has never seen the sea, only heard about it.");
            Add(PM.QLanterns, Mount.Ceiling, 5, "Paper Lanterns", 60, 2, 3, "Two lanterns and a koi that wanted to be one.");
            Add(PM.QMirrorBall, Mount.Ceiling, 5, "Mirror Ball", 210, 4, 6, "Turns with the music. The fish pretend not to like it.");
            // ---------------- rugs
            Add(PM.R_Persian, Mount.Rug, 4, "Persian Carp Rug", 190, 4, 4, "Four hundred knots per square inch, one hundred of them fish.");
            Add(PM.R_Koi, Mount.Rug, 4, "Round Koi Rug", 120, 2, 3, "They have been chasing each other since it was woven.");
            Add(PM.R_Wave, Mount.Rug, 4, "Sunset Wave Rug", 90, 1, 3, "1974 called. It wants to lie down on this.");
            Add(PM.R_Stripe, Mount.Rug, 4, "Striped Fish Rug", 55, 0, 2, "Hides stains, fish and stained fish.");
            Add(PM.R_Mat, Mount.Rug, 4, "Doormat", 18, 0, 1, "WIPE YOUR FINS. A polite reminder.");
            // ---------------- paintings
            Pic(PM.A_Barnaby, 1.0f, Frame.Gilt, "Great-Uncle Barnaby", 0, 0, 5, "Founder of the shop, winner of nothing, owner of that look.");
            Pic(PM.A_Pearl, 0.9f, Frame.Gilt, "Fish with a Pearl Earring", 340, 5, 6, "She looks at you. She knows about the gravel.");
            Pic(PM.A_Mona, 0.9f, Frame.Gilt, "Mona and the Koi", 900, 9, 10, "The smile is a mystery. The koi isn't.");
            Pic(PM.A_Admiral, 0.95f, Frame.Gilt, "The Admiral", 280, 4, 5, "Never lost a battle. Never fought one, either.");
            Pic(PM.A_Vincent, 0.9f, Frame.Wood, "Self-Portrait with Bandage", 420, 6, 7, "He had a disagreement with a crab.");
            Pic(PM.A_Kiss, 0.9f, Frame.Gilt, "The Kiss", 480, 7, 7, "Two fish, one moment, a lot of gold leaf.");
            Pic(PM.A_Scream, 0.9f, Frame.Black, "The Scream (Ammonia 4.0)", 520, 7, 7, "What everybody looks like at their first water test.");
            Pic(PM.A_Gothic, 1.0f, Frame.Wood, "American Aquarist", 380, 5, 6, "The pitchfork is for the algae. Probably.");
            Pic(PM.A_Adam, 0.8f, Frame.Gilt, "The Creation of Axolotl", 700, 8, 8, "One reaches out. The other one has eight arms and can't be bothered.");
            Pic(PM.A_Watch, 0.95f, Frame.Gilt, "The Night Shift", 850, 9, 9, "Painted by candlelight, because nobody had paid the bill.");
            Pic(PM.A_Keeper, 0.9f, Frame.Wood, "The Old Keeper", 180, 3, 4, "Forty years of light. Two words a year.");
            Pic(PM.A_Lady, 1.0f, Frame.Gilt, "Lady with Goldfinch", 460, 6, 6, "The bird moved in during the second sitting.");
            Pic(PM.A_Baroness, 1.0f, Frame.Gilt, "The Baroness at Midnight", 400, 6, 6, "No mirror ever showed her, so somebody had to paint her.");
            Pic(PM.A_Rider, 1.0f, Frame.Gilt, "Bonapartfish Crossing the Reef", 620, 8, 8, "Small fish, large hat, patient seahorse.");
            Pic(PM.A_Lion, 0.9f, Frame.Gilt, "His Majesty", 300, 5, 5, "A lion in a ruff. He agreed to it once.");
            Pic(PM.A_Frogking, 0.7f, Frame.Gilt, "The Frog King", 220, 4, 5, "Kiss at your own risk.");
            Pic(PM.A_Rex, 0.7f, Frame.Black, "The Vitruvian Rex", 160, 3, 4, "The arms were a problem from the start.");
            Pic(PM.A_Family, 0.6f, Frame.Wood, "Family Portrait", 90, 1, 3, "Everybody blinked, so they painted it instead.");
            Pic(PM.A_Anemones, 0.8f, Frame.White, "Vase with Anemones", 200, 4, 4, "Still life. Mostly still.");
            Pic(PM.A_Stilllife, 0.6f, Frame.Wood, "Still Life, Nearly", 120, 2, 3, "The skull, the candle and the gold held still. The goldfish didn't.");
            Pic(PM.A_Storm, 0.7f, Frame.Wood, "Storm at Sea", 170, 3, 4, "The ship is fine. The ship is fine. The ship is fine.");
            Pic(PM.A_Lilies, 0.7f, Frame.White, "Water Lilies", 360, 5, 5, "Best seen from across the room, or without glasses.");
            Pic(PM.A_Starry, 0.75f, Frame.Wood, "Starry Bay", 560, 7, 7, "He painted what he saw through an unwiped pane.");
            Pic(PM.A_Wave, 0.72f, Frame.Black, "The Great Splash", 440, 6, 6, "Somebody jumped in.");
            Pic(PM.A_Pond, 0.6f, Frame.Wood, "Evening Pond", 75, 1, 3, "Frogs not shown. Frogs heard.");
            Pic(PM.A_Mondrian, 0.65f, Frame.White, "Composition with Guppy", 240, 4, 4, "It took him a year. The guppy took a minute.");
            Pic(PM.A_Goldies, 0.6f, Frame.Wood, "Goldie I to VI", 60, 1, 3, "In loving memory of the first five.");
            Pic(PM.A_Stitch, 0.55f, Frame.Wood, "Cross-Stitch Sampler", 30, 0, 2, "Home is where the tank is.");
            Pic(PM.A_Popart, 0.75f, Frame.White, "Four Puffers, Four Colours", 380, 5, 5, "Fifteen minutes of fame, in quarters.");
            Pic(PM.A_Banana, 0.55f, Frame.White, "This Is Not a Banana", 999, 10, 9, "It's a fish. Look again. Now you can't unsee it.");
            // ---------------- posters, photographs, charts
            Pic(PM.A_Harbour, 0.95f, Frame.Poster, "Visit Harbour Heights!", 22, 0, 2, "It smells better on paper.");
            Pic(PM.A_Zoo, 0.95f, Frame.Poster, "Wildwood Zoo", 22, 1, 2, "They are looking at you, too.");
            Pic(PM.A_Bay, 0.95f, Frame.Poster, "Sea Life Bay", 28, 2, 2, "The first five rows WILL get wet.");
            Pic(PM.A_Splash, 0.95f, Frame.Poster, "Splashtopia", 22, 1, 2, "No running, no diving, no eels.");
            Pic(PM.A_Surf, 0.95f, Frame.Poster, "Finn & the Flippers", 22, 0, 2, "Beach stage, Saturday, 8 PM. Bring your own sponge.");
            Pic(PM.A_Jazz, 0.95f, Frame.Poster, "Shrimp Louis Quartet", 26, 2, 2, "Ten legs of pure rhythm. Every Friday, until somebody complains.");
            Pic(PM.A_Metal, 0.95f, Frame.Poster, "The Gillotines", 26, 2, 2, "Louder than the filter. Loud even in a frame.");
            Pic(PM.A_Bmovie, 0.95f, Frame.Poster, "Attack of the 50 ft Shrimp", 26, 1, 2, "The cocktail sauce was not enough.");
            Pic(PM.A_Brush, 0.95f, Frame.Poster, "Twice a Day!", 18, 0, 1, "Dr. Molar's advice, for you and your piranha.");
            Pic(PM.A_Dive, 0.95f, Frame.Poster, "Dive Safely", 24, 1, 2, "Rule one: breathe. The other three are about looking good.");
            Pic(PM.A_Hang, 0.95f, Frame.Poster, "Hang in There", 18, 0, 2, "The classic. The cat was unavailable.");
            Pic(PM.A_Menu, 0.95f, Frame.Poster, "Today's Menu", 20, 2, 1, "Salmon: he left. Eel: on holiday. Cucumber: yes.");
            Pic(PM.A_Fishchart, 1.0f, Frame.Poster, "Know Your Fish", 35, 0, 3, "If it isn't on here, it may be a rock.");
            Pic(PM.A_Landchart, 1.0f, Frame.Poster, "Animals of the Terrarium", 35, 2, 3, "Know who is behind the leaf.");
            Pic(PM.A_Anatomy, 0.65f, Frame.Poster, "The Goldfish, Explained", 30, 1, 2, "It's mostly fish in there.");
            Pic(PM.A_Blueprint, 0.6f, Frame.Black, "Project: Bigger Guppy", 40, 3, 2, "Top secret. Revision 17. It bit him again.");
            Pic(PM.A_Eyechart, 0.7f, Frame.Bare, "Eye Chart", 15, 0, 1, "Read it out loud. No, all in one go.");
            Pic(PM.A_Evolution, 0.55f, Frame.Black, "Progress", 85, 3, 4, "From the pond to the apron in only 400 million years.");
            Pic(PM.A_Cycle, 0.75f, Frame.Black, "The Circle of Life", 45, 1, 2, "Fish eats, fish... you know, you clean. Forever.");
            Pic(PM.A_Enamel, 0.6f, Frame.Enamel, "Old Shop Sign", 110, 2, 4, "Enamel, 1974. Still not quite clean.");
            Pic(PM.A_Teamwork, 0.55f, Frame.Black, "Teamwork", 20, 0, 1, "Because it takes four of us to break one filter.");
            Pic(PM.A_Fins, 0.65f, Frame.Bare, "Wash Your Fins", 12, 0, 1, "All of them. The health inspector was very clear.");
            Pic(PM.A_Eotm, 0.65f, Frame.Wood, "Employee of the Month", 25, 1, 3, "The filter won again. Never late, never complains.");
            Pic(PM.A_Lost, 0.5f, Frame.Tape, "LOST FISH", 5, 0, 1, "Last seen: in the tank. Then: not in the tank.");
            Pic(PM.A_Farm, 0.6f, Frame.Wood, "Bigfin Farm", 50, 2, 2, "Free-range fish. Happy, wet, slightly muddy.");
            Pic(PM.A_Carp, 1.15f, Frame.Bare, "Carp Scroll", 130, 3, 4, "Swims upstream, against the wallpaper.");
            Pic(PM.A_Map, 0.8f, Frame.Wood, "Map of the Bay", 140, 4, 4, "Drawn from memory, in the rain. X marks the good sponge.");
            Pic(PM.A_Whale, 0.75f, Frame.White, "The Great Whale", 95, 3, 3, "A constellation. Best seen with the tank lights off.");
            Pic(PM.A_Opening, 0.55f, Frame.Black, "Opening Day", 40, 0, 3, "The first photograph of the shop. That's not a stain, that's Barnaby.");
            Pic(PM.A_Crayon, 0.45f, Frame.Tape, "My Fish Bob", 8, 0, 2, "By Timmy, 6. Bob says it's a good likeness.");
        }

        /// <summary>What the shop starts with, already hanging: model, place in the shop, way it faces.</summary>
        public static readonly (PM m, Vector3 at, float yaw)[] Starter =
        {
            (PM.A_Barnaby, new Vector3(-7f, 2.4f, -2.3f), 90), (PM.QFishClock, new Vector3(0f, 2.62f, -5f), 0),
            (PM.A_Harbour, new Vector3(-2.65f, 2.05f, -5f), 0), (PM.A_Fishchart, new Vector3(2.55f, 1.95f, -5f), 0),
            (PM.A_Enamel, new Vector3(1.35f, 2.05f, -5f), 0), (PM.A_Opening, new Vector3(-7f, 2.25f, -3.6f), 90),
            (PM.QLifeRing, new Vector3(-7f, 2.3f, 3.85f), 90), (PM.QFlags, new Vector3(-4.6f, 2.88f, -5f), 0),
            (PM.QNet, new Vector3(7f, 2.05f, 0.35f), 270), (PM.A_Fins, new Vector3(1.75f, 2.3f, 5f), 180),
            (PM.A_Stitch, new Vector3(-1.75f, 2.1f, 5f), 180), (PM.QMobile, new Vector3(-2.0f, 3.4f, 1.6f), 25),
            (PM.QPalm, new Vector3(-6.26f, 0f, 4.3f), 180), (PM.QMonstera, new Vector3(6.38f, 0f, 4.4f), 180),
            (PM.R_Mat, new Vector3(0f, 0f, 4.25f), 0), (PM.R_Koi, new Vector3(0f, 0f, 1.2f), 0),
            (PM.QBass, new Vector3(5.85f, 1.95f, -5f), 0), (PM.A_Evolution, new Vector3(-0.45f, 1.8f, -5f), 0),
            (PM.A_Zoo, new Vector3(-6.0f, 2.05f, -5f), 0), (PM.A_Bay, new Vector3(7f, 2.0f, 2.7f), 270),
            (PM.QLights, new Vector3(7f, 2.95f, 2.7f), 270), (PM.A_Pond, new Vector3(-7f, 2.1f, -0.35f), 90),
            (PM.QFern, new Vector3(-6.5f, 2.5f, 5f), 180), (PM.QFern, new Vector3(6.5f, 2.5f, 5f), 180),
            (PM.QCoats, new Vector3(6.6f, 0f, -2.42f), 270), (PM.QGlobe, new Vector3(6.5f, 0f, 0.35f), 270),
            (PM.R_Stripe, new Vector3(2.75f, 0f, 2.95f), 0),
            // the back room
            (PM.A_Cycle, new Vector3(-7f, 1.75f, -7.0f), 90), (PM.A_Eotm, new Vector3(0.1f, 1.75f, -5.2f), 180),
            (PM.A_Teamwork, new Vector3(1.35f, 1.8f, -5.2f), 180), (PM.QCork, new Vector3(7f, 1.7f, -8.4f), 270),
            (PM.A_Lost, new Vector3(1.55f, 1.6f, -10.2f), 0), (PM.QHooks, new Vector3(2.55f, 1.75f, -5.2f), 180),
            (PM.A_Bmovie, new Vector3(7f, 1.8f, -6.7f), 270), (PM.QHelmet, new Vector3(-6.62f, 0f, -0.3f), 90)
        };

        /// <summary>What a shopper says about something that hangs in the shop.</summary>
        public static string Remark(PM m, System.Random rng)
        {
            var r = Get(m);
            switch (m)
            {
                case PM.QWhale: return "Is that a REAL whale?";
                case PM.QBass: return "Please don't press the button.";
                case PM.QNeptune: return "Is he... mopping?";
                case PM.QPorthole: return "I didn't know we were at sea level.";
                case PM.QHelmet: return "The helmet just blinked at me.";
                case PM.A_Barnaby: return "Who's the gentleman with the look?";
                case PM.A_Banana: return "So is it a banana or isn't it?";
                case PM.A_Lost: return "I think I saw that fish. In March.";
                case PM.QCutout: return "Ooh! Take one of me on the goldfish!";
                case PM.QArcade: return "I had the high score on that once.";
            }
            if (r.page <= 1)
                return Pick(rng, "\"" + r.name + "\". Bold.", "Is that an original?", "My aunt has the same one. Smaller.",
                    "I don't know art, but I know fish.");
            return Pick(rng, "Love the " + r.name.ToLowerInvariant() + "!", "Ha! Nice " + r.name.ToLowerInvariant() + ".", "Cosy in here.",
                "Where did you get the " + r.name.ToLowerInvariant() + "?");
        }

        static string Pick(System.Random rng, params string[] a) => a[rng.Next(a.Length)];

        /// <summary>Charm of the sales room: every kind of piece counts once.</summary>
        public static int Charm(World w)
        {
            if (w == null || w.locId != 0) return 0;
            int c = 0;
            counted.Clear();
            foreach (var p in w.props.Values)
                if (IsUp(p) && w.root.InverseTransformPoint(p.T.position).z > -5.1f && counted.Add(p.def.model)) c += Get(p.def.model).charm;
            return c;
        }
        static readonly HashSet<PM> counted = new HashSet<PM>();
        /// <summary>From here on more charm doesn't bring more customers.</summary>
        public const int FullCharm = 180;
        /// <summary>How much sooner the next shopper comes (0..0.35).</summary>
        public static float Pull(int charm) => 0.35f * Mathf.Clamp01(charm / (float)FullCharm);
    }
}

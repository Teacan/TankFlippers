using UnityEngine;

namespace TF
{
    /// <summary>One track of the radio. The songs are composed for this game and rendered in FL Studio
    /// (projects and score: Tools/music); they live in Resources/Music.</summary>
    public class Song
    {
        public string file, title, artist, genre, cover;
        public float len, bpm;
        /// <summary>Beats per bar (3 = a waltz).</summary>
        public int bar = 4;
        public Color a, b;
        /// <summary>Hold music: the index of the old synthesized loop, or -1 for a real song.</summary>
        public int loop = -1;
    }

    public class Station
    {
        public string name, freq, slogan;
        public Color col;
        public int[] songs;
    }

    /// <summary>What the radio has on its shelves: songs, stations and the things DJ Clam says.</summary>
    public static class RadioDB
    {
        static Color H(string h) => Mats.Hex(h);

        /// <summary>The position in this list goes over the network: append, don't insert.</summary>
        public static readonly Song[] Songs =
        {
            new Song { file = "scrub_the_funk", title = "Scrub the Funk", artist = "The Sponge Brothers", genre = "Funk", len = 152.5f, bpm = 104, a = H("ff9a2e"), b = H("b8322a"), cover = "funk" },
            new Song { file = "lazy_goldfish", title = "Lazy Goldfish", artist = "Nap Bowl", genre = "Lo-Fi", len = 126.4f, bpm = 78, a = H("8a78e8"), b = H("3a2a78"), cover = "lofi" },
            new Song { file = "algae_bossa", title = "Algae Bossa", artist = "Barnacle Bossa Trio", genre = "Bossa Nova", len = 131.2f, bpm = 134, a = H("4ad89a"), b = H("0f6a6a"), cover = "bossa" },
            new Song { file = "surf_n_scrub", title = "Surf 'n' Scrub", artist = "Finn & The Flippers", genre = "Surf Rock", len = 113.5f, bpm = 168, a = H("ffd24a"), b = H("1a86d8"),
                cover = "surf" },
            new Song { file = "bubble_disco", title = "Bubble Disco", artist = "Blub Machine", genre = "Disco", len = 137.9f, bpm = 120, a = H("ff5ab8"), b = H("6a1aa8"), cover = "disco" },
            new Song { file = "night_shift_shrimp", title = "Night Shift Shrimp", artist = "Shrimp Louis Quartet", genre = "Sneaky Jazz", len = 113.6f, bpm = 118, a = H("3a5a9a"), b = H("0c1230"),
                cover = "sneaky" },
            new Song { file = "captain_flippers_polka", title = "Captain Flipper's Polka", artist = "Capt. Flipper & his Accordion", genre = "Polka", len = 159.0f, bpm = 132, a = H("ff6a5a"),
                b = H("a81a34"), cover = "polka" },
            new Song { file = "moonjelly_waltz", title = "Moonjelly Waltz", artist = "The Drift-Offs", genre = "Waltz", len = 161.0f, bpm = 92, bar = 3, a = H("6ab8ff"), b = H("1a2a7a"),
                cover = "waltz" },
            new Song { file = "coral_skank", title = "Coral Skank", artist = "Reef Turtle Sound System", genre = "Dub Reggae", len = 164.8f, bpm = 76, a = H("ffc832"), b = H("1a8a4a"),
                cover = "reggae" },
            new Song { file = "pressure_washer", title = "Pressure Washer", artist = "NEON GUPPY '86", genre = "Synthwave", len = 146.1f, bpm = 126, a = H("ff4a9a"), b = H("2a1068"),
                cover = "synth" },
            // the game's first soundtrack found a new job
            Hold(0, "Please Hold", 88), Hold(1, "Still Holding", 108), Hold(2, "Your Call Is Important", 100),
            Hold(3, "Department of Departments", 118), Hold(4, "Press 9 for Sharks", 104), Hold(5, "Almost There (Extended Mix)", 126),
        };
        static Song Hold(int loop, string title, float bpm) => new Song { title = title, artist = "AquaCorp Customer Care", genre = "Hold Music", len = 64, bpm = bpm, loop = loop, a = H("9aa8b8"),
            b = H("4a5668"), cover = "hold" };

        public const int Funk = 0, Lofi = 1, Bossa = 2, Surf = 3, Disco = 4, Sneaky = 5, Polka = 6, Waltz = 7, Reggae = 8, Synth = 9;
        /// <summary>How many real songs there are (the hold loops come after them).</summary>
        public const int Real = 10;

        public static readonly Station[] Stations =
        {
            new Station { name = "Flipper FM", freq = "98.7", slogan = "All the hits. Some of the misses.", col = H("ff8a2a"),
                songs = new[] { Funk, Lofi, Bossa, Surf, Disco, Sneaky, Polka, Waltz, Reggae, Synth } },
            new Station { name = "Reef Grooves", freq = "101.3", slogan = "Shake your tail fin.", col = H("ff4fa0"), songs = new[] { Funk, Disco, Reggae, Synth, Surf, Polka } },
            new Station { name = "Lagoon Lounge", freq = "88.8", slogan = "Music to scrub slowly to.", col = H("22b8a8"), songs = new[] { Lofi, Bossa, Waltz, Sneaky } },
            new Station { name = "AquaCorp Hold", freq = "555", slogan = "Your call is important to us.", col = H("7a8a9e"), songs = new[] { 10, 11, 12, 13, 14, 15 } },
        };

        /// <summary>Lake and villa: something to tiptoe to. The alarm: something to run to.</summary>
        public static readonly int[] NightSongs = { Sneaky, Waltz, Lofi }, ChaseSongs = { Surf };

        /// <summary>Seconds of each station jingle (Resources/Music/jingle_1..4).</summary>
        public static readonly float[] JingleLen = { 0, 6.0f, 5.7f, 5.1f, 6.0f };
        /// <summary>Which jingle a station uses (0 = it has none: hold music doesn't say hello).</summary>
        public static int JingleOf(int station, int n) => station == 0 ? 1 + n % 3 : station == 1 ? 1 + n % 2 : station == 2 ? 4 : 0;

        public static readonly string[] Lines =
        {
            "You're listening to Flipper FM, the only station that transmits under water.",
            "DJ Clam here. I'd wave, but I'm mostly shell.",
            "Traffic: one van, badly parked in Harbour Heights. You know who you are.",
            "Weather: wet. Inside the tanks, anyway.",
            "Scrub in time with the music. Or don't. The algae can't dance either.",
            "This song goes out to a goldfish who has already forgotten it.",
            "Remember: fresh water, salt water, coffee. Only two of those go in a tank.",
            "A shout-out to Grandma Edna, who requested this one. And the next forty.",
            "Flipper FM: fin-tastic music, fish-shaped microphones.",
            "Lost: one snail. Last seen last Tuesday, still in the same place.",
            "If your filter hums along, please sing louder.",
            "Our lawyers ask me to say: do not play air guitar with a live eel.",
            "Tank Flippers: turning green tanks clear and clear floors wet.",
            "Coming up: more music. After that: also music. We only have the one idea.",
            "This hour is sponsored by nobody. AquaCorp offered. We hung up.",
            "Caller number nine wins a slightly used sponge!",
        };
        public static readonly string[] HoldLines =
        {
            "Your call is important to us. You are number 4,817 in the queue.",
            "Did you know? You can also be ignored online.",
            "All our sharks are currently busy. Please stay in the water.",
            "This call may be recorded and laughed at.",
        };
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What people sound like when they talk: a language nobody speaks, said by voices that sound like people. Every named person
    /// has a
    /// voice of their own, everybody else gets one that goes with their age and build. The recordings (Resources/Talk, one file per voice
    /// with
    /// two dozen sentences, talk.txt = where each one starts, its mood and how far the mouth is open) are made by
    /// Tools/voice/people.py.</summary>
    public class Voice : MonoBehaviour
    {
        /// <summary>One sentence: s says, q asks, e is delighted, a is furious, o is hurt, h hums.</summary>
        struct Line
        {
            public char mood;
            public float at, len;
            public string lips;
        }

        class Bank
        {
            public string name;
            public readonly List<Line> lines = new List<Line>();
            public ResourceRequest load;
            public AudioClip clip;
            public int last = -1;
        }

        class Talk
        {
            public Bank bank;
            public Line line;
            public CharRig rig;
            public Transform who;
            public Vector3 up;
            public float vol, pitch, wait;
        }

        class Mouth
        {
            public AudioSource s;
            public Talk t;
            public bool hush;
        }

        /// <summary>Seconds per letter of `lips` (LIP in people.py).</summary>
        const float LipStep = 0.04f;

        static Voice host;
        static Dictionary<string, Bank> banks;
        readonly List<Talk> waiting = new List<Talk>();
        readonly List<Mouth> mouths = new List<Mouth>();

        // ------------------------------------------------------------------ who has which voice
        /// <summary>In the order of `Crowd.cast`.</summary>
        static readonly string[] Cast =
        {
            "", "edna", "student", "dentist", "mum", "chef", "lady", "kraken", "farmer", "curator", "keeper", "shark", "dave", "tanaka",
                "ranger",
            "police", "butler", "baroness", "moss", "director", "marina", "sparky", "volta", "crystal", "bruno", "juno", "desk", "nurse",
        };

        /// <summary>The players only ever cry out (HurtView), in the order of `CharArt.PlayerNames`.</summary>
        static readonly string[] Heroes = { "man4", "woman4", "dave", "man3", "lad", "big1", "man5", "woman3", "kid1", "woman5", "man1",
            "man2" };

        public static string NameOf(CharLook l, int seed)
        {
            if (l != null && l.hero >= 0) return Heroes[l.hero % Heroes.Length];
            var p = l?.npc;
            if (p == null) return "man" + (1 + (seed & 0x7fffffff) % 5);
            if (p.no < 100) return Cast[Mathf.Clamp(p.no, 1, Cast.Length - 1)];
            int n = p.no;
            switch (p.body)
            {
                case "Toddler": return "toddler";
                case "Kid": return n % 2 == 0 ? "kid1" : "kid2";
                case "Granny": return n % 2 == 0 ? "granny1" : "granny2";
                case "Grandpa": return n % 2 == 0 ? "grandpa1" : "grandpa2";
            }
            if (p.lash) return "woman" + (1 + n * 5 % 6);
            if (p.roles.Contains("s")) return "lad";
            return p.beard && p.belly > 0.2f ? n % 2 == 0 ? "big1" : "big2" : "man" + (1 + n * 3 % 5);
        }

        // ------------------------------------------------------------------ what a written line sounds like
        /// <summary>The mood of a line, from its face and its punctuation.</summary>
        public static char MoodOf(string text, Face face = Face.Neutral)
        {
            string low = text.ToLowerInvariant();
            if (low.Contains("aaa") || low.StartsWith("ow") || low.StartsWith("ouch") || low.StartsWith("argh")) return 'o';
            bool bang = text.IndexOf('!') >= 0;
            if (face == Face.Angry || bang && Shouted(text)) return 'a';
            if (face == Face.Laugh) return 'e';
            int letters = 0;
            foreach (char c in text) if (char.IsLetter(c)) letters++;
            if (letters < 4 || low.StartsWith("hm") || text[0] == '*') return 'h';
            return text.TrimEnd(' ', '*', '"').EndsWith("?") ? 'q' : bang ? 'e' : 's';
        }

        /// <summary>A WORD in capitals.</summary>
        static bool Shouted(string text)
        {
            int run = 0;
            foreach (char c in text)
            {
                run = char.IsUpper(c) ? run + 1 : 0;
                if (run >= 3) return true;
            }
            return false;
        }

        /// <summary>About as long as reading it would take, and not the one from just now.</summary>
        static int Pick(Bank b, char mood, string text)
        {
            float want = Mathf.Clamp(text.Length * 0.058f, 0.3f, 4f);
            int best = -1, second = -1;
            float d1 = 99, d2 = 99;
            for (int i = 0; i < b.lines.Count; i++)
            {
                if (b.lines[i].mood != mood || i == b.last) continue;
                float d = Mathf.Abs(b.lines[i].len - want);
                if (d < d1) (second, d2, best, d1) = (best, d1, i, d);
                else if (d < d2) (second, d2) = (i, d);
            }
            if (best < 0) return b.last >= 0 && b.lines[b.last].mood == mood ? b.last : mood == 's' ? -1 : Pick(b, 's', text);
            return second >= 0 && d2 < d1 + 0.5f && (HashOf(text) & 1) == 1 ? second : best;
        }

        static uint HashOf(string s)
        {
            uint h = 2166136261;
            foreach (char c in s) h = (h ^ c) * 16777619;
            return h ^ h >> 15;
        }

        static void ReadTable()
        {
            banks = new Dictionary<string, Bank>();
            var file = Resources.Load<TextAsset>("Talk/talk");
            if (file == null) return;
            Bank b = null;
            foreach (var row in file.text.Split('\n'))
            {
                var c = row.Trim().Split(' ');
                if (c.Length == 1 && c[0].Length > 0) banks[c[0]] = b = new Bank { name = c[0] };
                else if (c.Length == 4 && b != null)
                    b.lines.Add(new Line { mood = c[0][0], at = int.Parse(c[1]) * 0.001f, len = int.Parse(c[2]) * 0.001f, lips = c[3] });
            }
        }

        // ------------------------------------------------------------------ talking
        /// <summary>A body says something: with the voice that goes with it, the lips and the head moving along.</summary>
        public static void Say(CharRig rig, string text, int seed, float vol = 0.9f, Face face = Face.Neutral)
        {
            if (rig == null || string.IsNullOrEmpty(text)) return;
            if (banks == null) ReadTable();
            rig.talkT = Mathf.Clamp(text.Length * 0.055f, 0.5f, 2.6f);
            var cam = PlayerController.Cam;
            // (too far away to hear)
            if (cam != null && (cam.transform.position - rig.transform.position).sqrMagnitude > 24f * 24f) return;
            if (!banks.TryGetValue(NameOf(rig.made, seed), out var b)) return;
            if (host == null)
            {
                var go = new GameObject("Voices");
                DontDestroyOnLoad(go);
                host = go.AddComponent<Voice>();
            }
            int i = Pick(b, MoodOf(text, face), text);
            if (i < 0 || host.waiting.Count > 5) return;
            b.last = i;
            // nobody in town has exactly the voice of somebody else, and nobody says the same thing twice in quite the same way
            int no = rig.made?.npc != null && rig.made.npc.no >= 100 ? rig.made.npc.no : 0;
            float pitch = 1f + (no == 0 ? 0f : (no * 37 % 11 - 5) * 0.011f) + ((HashOf(text) >> 8 & 15) - 7.5f) * 0.002f;
            host.waiting.RemoveAll(w => w.who == rig.transform);
            host.waiting.Add(new Talk { bank = b, line = b.lines[i], rig = rig, who = rig.transform, up = Vector3.up * (rig.height * 0.92f),
                vol = vol, pitch = pitch });
        }

        /// <summary>Is the recording there yet? (The first word of a voice takes a moment.)</summary>
        static bool Ready(Bank b)
        {
            if (b.clip == null)
            {
                if (b.load == null) b.load = Resources.LoadAsync<AudioClip>("Talk/" + b.name);
                if (!b.load.isDone) return false;
                b.clip = b.load.asset as AudioClip;
                if (b.clip == null) return false;
            }
            if (b.clip.loadState == AudioDataLoadState.Unloaded) b.clip.LoadAudioData();
            return b.clip.loadState == AudioDataLoadState.Loaded;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var w = waiting[i];
                w.wait += dt;
                bool gone = w.who == null || w.wait > 2f;
                if (!gone && !Ready(w.bank)) continue;
                waiting.RemoveAt(i);
                if (!gone) Begin(w);
            }
            foreach (var m in mouths) if (m.t != null) Go(m, dt);
        }

        void Begin(Talk w)
        {
            // the same mouth says one thing at a time: what it was saying breaks off
            foreach (var o in mouths) if (o.t != null && o.t.who == w.who) o.hush = true;
            Mouth m = null;
            foreach (var o in mouths) if (o.t == null) { m = o; break; }
            if (m == null)
            {
                if (mouths.Count >= 8) return;
                m = new Mouth { s = NewSource() };
                OnMouth?.Invoke(m.s);
                mouths.Add(m);
            }
            m.t = w;
            m.hush = false;
            m.s.transform.position = w.who.position + w.up;
            m.s.clip = w.bank.clip;
            m.s.pitch = w.pitch;
            m.s.volume = Loud(w);
            m.s.time = w.line.at;
            m.s.Play();
            if (w.rig != null) w.rig.talkT = w.line.len / w.pitch;
        }

        static float Loud(Talk t) => t.vol * Options.MasterVol * Options.SfxVol;

        void Go(Mouth m, float dt)
        {
            var t = m.t;
            float at = m.s.isPlaying ? m.s.time - t.line.at : 99f;
            if (m.hush) m.s.volume -= dt * 12f;
            // (the pause behind each sentence is 0.16 s: room enough to stop in)
            if (at > t.line.len + 0.03f || m.hush && m.s.volume <= 0.01f || t.who == null)
            {
                m.s.Stop();
                m.s.clip = null;
                if (t.rig != null && !m.hush) (t.rig.talkOpen, t.rig.talkT) = (-1f, 0f);
                m.t = null;
                return;
            }
            m.s.transform.position = t.who.position + t.up;
            if (m.hush || t.rig == null) return;
            int k = Mathf.Clamp((int)(at / LipStep), 0, t.line.lips.Length - 1);
            char c = t.line.lips[k];
            t.rig.talkOpen = (c <= '9' ? c - '0' : c - 'a' + 10) / 15f;
            t.rig.talkT = Mathf.Max(0.05f, (t.line.len - at) / t.pitch);
        }

        AudioSource NewSource()
        {
            var g = new GameObject("Mouth");
            g.transform.SetParent(transform);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            // (somebody on your left is on your left, but never only in one ear)
            s.spatialBlend = 1f;
            s.spread = 60f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f;
            s.maxDistance = 22f;
            s.dopplerLevel = 0;
            s.priority = 40;
            return s;
        }

        // ------------------------------------------------------------------ for the tests
        public static System.Action<AudioSource> OnMouth;
        /// <summary>How many mouths are speaking right now.</summary>
        public static int Speaking
        {
            get
            {
                int n = 0;
                if (host != null) foreach (var m in host.mouths) if (m.t != null && m.s.isPlaying) n++;
                return n;
            }
        }

        /// <summary>How many sentences of each mood a voice has ("" = there is no such voice).</summary>
        public static string Moods(string name)
        {
            if (banks == null) ReadTable();
            if (!banks.TryGetValue(name, out var b)) return "";
            string o = "";
            foreach (char m in "sqeaoh")
            {
                int n = 0;
                foreach (var l in b.lines) if (l.mood == m) n++;
                o += m + n.ToString() + " ";
            }
            return o;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>What is on air: sent to everybody whenever it changes (Op.Radio).</summary>
    public struct Cue
    {
        public byte station, mood, song, jingle, line;
        /// <summary>Seconds into the song; negative while the jingle before it is still running.</summary>
        public float pos;
        /// <summary>Who asked for it (World.NoOne = the station itself).</summary>
        public ulong by;
        /// <summary>Only a clock check, nothing changed.</summary>
        public bool sync;
        /// <summary>The sender's clock when this was written, in ms: a guest who reads it late (loading a town) still knows the
        /// place.</summary>
        public long clock;

        public void Write(W w) => w.B(station).B(mood).B(song).B(jingle).B(line).F(pos).U(by).Bo(sync).L((long)(Radio.Clock * 1000));
        public static Cue Read(R r) => new Cue { station = r.B(), mood = r.B(), song = r.B(), jingle = r.B(), line = r.B(), pos = r.F(),
            by = r.U(), sync = r.Bo(), clock = r.L() };
    }

    /// <summary>The radio: plays the songs in Resources/Music in a shuffled rotation, on four stations, with jingles.
    /// The host is the DJ (<see cref="Direct"/>) and tells everybody what is on (<see cref="Cue"/>), so the whole crew hears
    /// the same bar at the same time; on the title screen every game is its own DJ. Volume and on / off are personal.
    /// Night jobs sneak (<see cref="RadioDB.NightSongs"/>), an alarm puts the chase song on.</summary>
    public class Radio : MonoBehaviour
    {
        public static Radio I;
        public const byte Day = 0, Night = 1, Chase = 2, Title = 3;
        const byte None = 255;
        /// <summary>The songs are mastered to −16 LUFS: this much of the slider sits under the sound effects.</summary>
        const float Gain = 0.62f;

        class Deck
        {
            public AudioSource src;
            public AudioClip clip;
            public ResourceRequest req;
            public bool owned;
            public float vol, target, rate = 1f;
        }

        readonly Deck[] decks = new Deck[2];
        int cur;
        AudioSource jingle, tuner;
        Cue now = new Cue { song = None, mood = Title, by = World.NoOne };
        double started;
        /// <summary>Guest: how far the host's clock is ahead of mine, by its last messages. A message can only be late, never early:
        /// the largest one is the truth.</summary>
        readonly List<double> leads = new List<double>();
        World leadsOf;
        const float SyncEvery = 3f;
        int area = -1, songsSinceJingle, jingleNo;
        float onK = 1f, driftT, syncT, cmdCd;
        readonly List<int> bag = new List<int>(), history = new List<int>();
        System.Random rng;

        /// <summary>Goes up with every change (page key of the phone).</summary>
        public static int Version;
        public static Cue Now => I != null ? I.now : new Cue { song = None };
        public static bool HasSong => I != null && I.now.song < RadioDB.Songs.Length;
        public static Song Song => HasSong ? RadioDB.Songs[I.now.song] : null;
        public static Station Station => RadioDB.Stations[I != null ? I.now.station : 0];
        /// <summary>Seconds into the song (negative during the jingle).</summary>
        public static float Pos => I != null ? (float)(Clock - I.started) : 0;
        /// <summary>Can be heard right now.</summary>
        public static bool Playing => I != null && On && Options.MasterVol * Options.MusicVol > 0.001f && I.decks[I.cur].src.isPlaying;
        internal static double Clock => Time.realtimeSinceStartupAsDouble;
        /// <summary>A guest of somebody else's game: the host picks the music.</summary>
        static bool Following => World.I != null && !NetBoot.IsServer;

        static bool on = true, onRead;

        /// <summary>My own radio switch (saved on this PC).</summary>
        public static bool On
        {
            get
            {
                if (!onRead) { on = PlayerPrefs.GetInt("radio", 1) == 1; onRead = true; }
                return on;
            }
            set
            {
                on = value;
                onRead = true;
                PlayerPrefs.SetInt("radio", on ? 1 : 0);
                Version++;
                if (I != null)
                {
                    I.Tune();
                    if (on) RadioCard.Show(); else RadioCard.Off();
                }
            }
        }

        public static Radio Get()
        {
            if (I == null)
            {
                var g = new GameObject("Radio");
                DontDestroyOnLoad(g);
                g.AddComponent<Radio>();
            }
            return I;
        }

        /// <summary>The kind of place the game moved to (see <see cref="Music.Play"/>): 6 = a night job, 7 = the title.
        /// The song goes on when the place is just another day job.</summary>
        public static void Area(int track) => Get().area = track;

        void Awake()
        {
            I = this;
            rng = new System.Random(Environment.TickCount);
            AudioSource Src()
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0;
                s.volume = 0;
                s.priority = 0;
                s.ignoreListenerPause = true;
                return s;
            }
            for (int i = 0; i < 2; i++) decks[i] = new Deck { src = Src() };
            jingle = Src();
            tuner = Src();
            onK = On ? 1 : 0;
        }

        void OnDestroy() { if (I == this) I = null; }

        // ================================================================== the DJ (host, or anybody on the title screen)
        void Direct()
        {
            byte want = area == 7 || area < 0 ? Title : area != 6 ? Day
                : World.I != null && World.I.night != null && World.I.night.alarm == NightState.Alarm ? Chase : Night;
            if (area < 0) return;
            bool first = now.song == None;
            if (first || want != now.mood)
            {
                byte was = now.mood;
                now.mood = want;
                bag.Clear();
                if (want == Title) Put(RadioDB.Funk, 0, World.NoOne);
                else if (want == Chase) Put(Pick(RadioDB.ChaseSongs), 0, World.NoOne);
                else if (want == Night) Put(Pick(RadioDB.NightSongs), 0, World.NoOne);
                else Put(Pick(RadioDB.Stations[now.station].songs), first || was == Title ? RadioDB.JingleOf(now.station, jingleNo++) : 0,
                    World.NoOne);
                return;
            }
            if (Pos >= RadioDB.Songs[now.song].len + 0.25f) Advance(World.NoOne);
            if (World.I != null && (syncT -= Time.unscaledDeltaTime) <= 0)
            {
                syncT = SyncEvery;
                var c = now;
                c.pos = Pos;
                c.sync = true;
                World.I.S_Radio(c);
            }
        }

        /// <summary>Host: let everybody know the exact place in a moment (the song has just started, somebody has just joined).</summary>
        public static void Tell() { if (I != null) I.syncT = Mathf.Min(I.syncT, 0.15f); }

        int[] Playlist => now.mood == Chase ? RadioDB.ChaseSongs
            : now.mood == Night ? RadioDB.NightSongs
            : RadioDB.Stations[now.station].songs;

        /// <summary>The next song of the rotation; the station says hello after every other song.</summary>
        void Advance(ulong by)
        {
            bool hello = by == World.NoOne && now.mood != Chase && now.mood != Night && ++songsSinceJingle >= 2;
            if (hello) songsSinceJingle = 0;
            Put(Pick(Playlist), hello ? RadioDB.JingleOf(now.station, jingleNo++) : 0, by);
        }

        /// <summary>A shuffled bag: every song of the list once before any comes back, the last ones heard at the bottom.</summary>
        int Pick(int[] list)
        {
            if (list.Length == 1) return list[0];
            bag.RemoveAll(s => Array.IndexOf(list, s) < 0);
            if (bag.Count == 0)
            {
                bag.AddRange(list);
                for (int i = bag.Count - 1; i > 0; i--)
                {
                    int k = rng.Next(i + 1);
                    (bag[i], bag[k]) = (bag[k], bag[i]);
                }
                int keep = Mathf.Min(3, list.Length - 1, history.Count);
                for (int i = keep; i >= 1; i--)
                {
                    int h = history[history.Count - i];
                    if (bag.Remove(h)) bag.Add(h);
                }
            }
            int s0 = bag[0];
            bag.RemoveAt(0);
            return s0;
        }

        void Put(int song, int jing, ulong by)
        {
            bag.Remove(song);
            history.Add(song);
            if (history.Count > 40) history.RemoveAt(0);
            var c = now;
            c.song = (byte)song;
            c.jingle = (byte)jing;
            c.by = by;
            c.sync = false;
            c.pos = jing > 0 ? 0.35f - RadioDB.JingleLen[jing] : 0;
            c.line = (byte)rng.Next(256);
            syncT = SyncEvery;
            if (World.I != null && NetBoot.IsServer) World.I.S_Radio(c); else Apply(c);
        }

        public const byte CmdNext = 0, CmdPrev = 1, CmdStation = 2, CmdSong = 3;

        /// <summary>Host: somebody of the crew turned a knob (validated here).</summary>
        public void Command(ulong from, byte what, byte arg)
        {
            if (now.song == None || cmdCd > 0) return;
            cmdCd = 0.12f;
            switch (what)
            {
                case CmdNext: Advance(from); break;
                case CmdPrev:
                    if (Pos > 6f || history.Count < 2) { Put(now.song, 0, from); history.RemoveAt(history.Count - 1); }
                    else
                    {
                        history.RemoveAt(history.Count - 1);
                        int s = history[history.Count - 1];
                        history.RemoveAt(history.Count - 1);
                        Put(s, 0, from);
                    }
                    break;
                case CmdStation:
                    if (arg >= RadioDB.Stations.Length) return;
                    now.station = arg;
                    bag.Clear();
                    songsSinceJingle = 0;
                    Put(Pick(RadioDB.Stations[arg].songs), RadioDB.JingleOf(arg, jingleNo++), from);
                    break;
                case CmdSong:
                    if (arg >= RadioDB.Songs.Length) return;
                    Put(arg, 0, from);
                    break;
            }
        }

        /// <summary>Turn a knob: at the title screen right here, in a game via the host.</summary>
        public static void Send(byte what, int arg = 0)
        {
            if (I == null) return;
            if (!On) On = true;
            if (World.I == null || NetGame.I == null) I.Command(World.NoOne, what, (byte)arg);
            else NetGame.I.Cmd(new W().B(TF.Cmd.Radio).B(what).B((byte)arg).ToArray());
        }

        // ================================================================== the receiver (everybody)
        public void Apply(Cue c)
        {
            if (c.song >= RadioDB.Songs.Length || c.station >= RadioDB.Stations.Length || c.jingle >= RadioDB.JingleLen.Length) return;
            double start = Clock - c.pos;
            if (Following)
            {
                if (leadsOf != World.I) { leads.Clear(); leadsOf = World.I; }
                if (leads.Count >= 10) leads.RemoveAt(0); // (ten messages, half a minute: two PCs' clocks drift apart slowly)
                leads.Add(c.clock * 0.001 - Clock);
                double lead = leads[0];
                foreach (var l in leads) lead = Math.Max(lead, l);
                start = c.clock * 0.001 - c.pos - lead;
            }
            if (c.sync && c.song == now.song)
            {
                if (Following && Math.Abs(start - started) > 0.03) started = start;
                now.station = c.station;
                now.mood = c.mood;
                return;
            }
            bool retuned = now.song != None && (c.station != now.station || c.by != World.NoOne);
            bool ended = HasSong && Pos >= Song.len - 0.5f;
            float fade = c.mood == Chase && now.mood != Chase ? 0.3f : ended ? 0.25f : retuned ? 0.35f : 1.8f;
            now = c;
            now.sync = false;
            started = start;
            var old = decks[cur];
            old.target = 0;
            old.rate = 1f / fade;
            cur ^= 1;
            var d = decks[cur];
            Free(d, old);
            var song = RadioDB.Songs[c.song];
            d.vol = 0;
            d.target = 1;
            d.rate = 1f / 0.8f;
            if (song.loop >= 0) { d.clip = Music.Loop(song.loop); d.owned = false; }
            else d.req = Resources.LoadAsync<AudioClip>("Music/" + song.file);
            jingle.Stop();
            float at = c.jingle > 0 ? RadioDB.JingleLen[c.jingle] - 0.35f + Pos : -1;
            if (c.jingle > 0 && Pos < -1f)
            {
                var jc = Resources.Load<AudioClip>("Music/jingle_" + c.jingle);
                if (jc != null)
                {
                    jingle.clip = jc;
                    if (at > 0.1f && at < jc.length) jingle.time = at;
                    jingle.Play();
                }
            }
            if (retuned) Tune();
            Version++;
            if (On) RadioCard.Show();
        }

        void Free(Deck d, Deck other)
        {
            d.src.Stop();
            d.src.clip = null;
            d.req = null;
            if (d.owned && d.clip != null && d.clip != other.clip) Resources.UnloadAsset(d.clip);
            d.clip = null;
            d.owned = false;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            cmdCd -= dt;
            if (!Following) Direct();
            Keys();
            if (now.song == None) return;
            onK = Mathf.MoveTowards(onK, On ? 1 : 0, dt * 3f);
            float vol = Options.MasterVol * Options.MusicVol * Gain * onK * VoiceChat.Duck;
            var song = RadioDB.Songs[now.song];
            float pos = Pos;
            for (int i = 0; i < 2; i++)
            {
                var d = decks[i];
                if (d.clip == null && d.req != null && d.req.isDone)
                {
                    d.clip = d.req.asset as AudioClip;
                    d.owned = d.clip != null;
                    d.req = null;
                    // (the file knows best: songs may be re-rendered)
                    if (d.clip != null && i == cur && song.loop < 0) song.len = d.clip.length;
                    if (d.clip == null) d.clip = Music.Loop(i); // (a song file is missing: better the old loop than silence)
                }
                if (i == cur && d.clip != null && !d.src.isPlaying && pos >= 0 && pos < song.len - 0.5f)
                {
                    bool loop = song.loop >= 0;
                    d.src.clip = d.clip;
                    d.src.loop = loop;
                    // a song that just starts begins with its first note, a late one is faded in where the others are
                    if (pos < 0.4f)
                    {
                        d.vol = 1;
                        started = Clock;
                        Tell();
                    }
                    else { d.src.time = loop ? pos % d.clip.length : Mathf.Min(pos, d.clip.length - 0.1f); d.vol = 0; }
                    d.src.Play();
                    driftT = 2f;
                }
                d.vol = Mathf.MoveTowards(d.vol, d.target, d.rate * dt);
                d.src.volume = vol * d.vol;
                if (i != cur && d.vol <= 0 && (d.clip != null || d.req != null)) Free(d, decks[cur]);
            }
            // the sound card's clock and the PC's: the host follows its own sound, the guests jump to the host's place
            var a = decks[cur];
            if (a.src.isPlaying && song.loop < 0 && (driftT -= dt) <= 0)
            {
                driftT = 1.5f;
                float off = a.src.time - pos;
                if (Mathf.Abs(off) > (Following ? 0.12f : 0.05f) && pos < song.len - 2f)
                {
                    if (!Following) { started = Clock - a.src.time; Tell(); }
                    else if (pos > 0) { a.src.time = Mathf.Clamp(pos, 0, a.clip.length - 0.1f); driftT = 6f; }
                }
            }
            jingle.volume = vol;
            tuner.volume = vol * 0.5f;
            // (under water the ear itself is muffled: see Underwater)
        }

        void Keys()
        {
            bool typing = false;
            if (World.I == null)
            {
                var es = UnityEngine.EventSystems.EventSystem.current;
                typing = es != null && es.currentSelectedGameObject != null
                    && es.currentSelectedGameObject.GetComponent<TMPro.TMP_InputField>() != null;
            }
            bool ok = World.I == null ? !typing : !In.Blocked;
            if (!ok) return;
            if (In.Down(Key.N)) Send(CmdNext);
            if (In.Down(Key.M)) On = !On;
        }

        // ================================================================== the needle between two stations
        static AudioClip noise;
        void Tune()
        {
            if (noise == null) noise = MakeNoise();
            tuner.Stop();
            tuner.clip = noise;
            tuner.pitch = UnityEngine.Random.Range(0.9f, 1.15f);
            tuner.volume = Options.MasterVol * Options.MusicVol * Gain * 0.5f;
            tuner.Play();
        }

        static AudioClip MakeNoise()
        {
            const int SR = 32000;
            int n = (int)(SR * 0.42f);
            var b = new float[n];
            var r = new System.Random(3);
            float lo = 0, band = 0;
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, env = Mathf.Sin(t * Mathf.PI);
                float f = 0.12f + 0.3f * Mathf.Abs(Mathf.Sin(t * 7f)); // the filter sweeps as the needle passes stations
                float w = (float)(r.NextDouble() * 2 - 1);
                lo += f * band;
                float hi = w - lo - 0.5f * band;
                band += f * hi;
                ph += (900 + 1500 * Mathf.Abs(t - 0.45f) * 2) / SR;
                b[i] = (band * 0.34f + Mathf.Sin((float)(ph * 2 * Math.PI)) * 0.09f * (1 - t)) * env;
            }
            var c = AudioClip.Create("tuning", n, 1, SR, false);
            c.SetData(b, 0);
            return c;
        }

        // ================================================================== things that move to the music
        /// <summary>Beats since the song began (goes on ticking in silence, so nothing that dances stops dead).</summary>
        public static float Beats
        {
            get
            {
                if (!HasSong) return Time.unscaledTime * 2f;
                return Pos * Song.bpm / 60f;
            }
        }

        /// <summary>1 on the beat, falling to 0 before the next one; 0 while nothing plays.</summary>
        public static float Pulse
        {
            get
            {
                if (!Playing || Pos < 0) return 0;
                float f = Beats % 1f;
                return Mathf.Exp(-f * 5f);
            }
        }

        /// <summary>The dance step for the song on air: two hops a beat when it is slow, one when it is quick. False = no music.</summary>
        public static bool Dance(out float hops)
        {
            hops = 0;
            if (!Playing || Pos < 0) return false;
            hops = Beats * (Song.bpm < 100 ? 2f : 1f);
            return true;
        }

        static readonly float[] spec = new float[512], bands = new float[24];
        static int specFrame = -1;
        static float specMax = 1e-4f;

        /// <summary>The spectrum of the song in up to 24 bars, 0..1 each, smoothed for the eye.</summary>
        public static float Bar(int i, int count)
        {
            if (specFrame != Time.frameCount)
            {
                specFrame = Time.frameCount;
                bool p = On && I != null && (I.jingle.isPlaying || Playing);
                if (p) (I.jingle.isPlaying ? I.jingle : I.decks[I.cur].src).GetSpectrumData(spec, 0, FFTWindow.BlackmanHarris);
                float top = 0.0001f, hz = AudioSettings.outputSampleRate * 0.5f / spec.Length;
                float fall = Time.unscaledDeltaTime * 2.6f;
                for (int b = 0; b < bands.Length; b++)
                {
                    float f0 = 50f * Mathf.Pow(180f, b / (float)bands.Length), f1 = 50f * Mathf.Pow(180f, (b + 1f) / bands.Length);
                    int k0 = Mathf.Clamp(Mathf.FloorToInt(f0 / hz), 1, spec.Length - 1),
                        k1 = Mathf.Clamp(Mathf.CeilToInt(f1 / hz), k0 + 1, spec.Length);
                    float s = 0;
                    if (p) for (int k = k0; k < k1; k++) s = Mathf.Max(s, spec[k]);
                    s *= Mathf.Pow(f0 / 50f, 0.55f); // (music has less and less energy towards the top)
                    top = Mathf.Max(top, s);
                    float v = Mathf.Clamp01(Mathf.Pow(s / Mathf.Max(specMax, 1e-6f), 0.62f));
                    bands[b] = v > bands[b] ? Mathf.Lerp(bands[b], v, 0.6f) : Mathf.Max(v, bands[b] - fall);
                }
                specMax = Mathf.Max(top, Mathf.Lerp(specMax, top, Mathf.Min(1, Time.unscaledDeltaTime * 1.2f)));
            }
            return bands[Mathf.Clamp(Mathf.RoundToInt((i + 0.5f) / count * bands.Length - 0.5f), 0, bands.Length - 1)];
        }

        /// <summary>What the DJ says during the jingle.</summary>
        public static string Line
        {
            get
            {
                var l = Now.station == 3 ? RadioDB.HoldLines : RadioDB.Lines;
                return l[Now.line % l.Length].Replace("Flipper FM", Station.name);
            }
        }

        public static bool Talking => HasSong && Now.jingle > 0 && Pos < 0;
        /// <summary>For tests: names of the last songs, oldest first.</summary>
        public static string Log => I == null ? "" : string.Join(" > ", I.history.ConvertAll(s => RadioDB.Songs[s].title));
        public static AudioSource Source => I != null ? I.decks[I.cur].src : null;

        /// <summary>For tests: jump to a place in the song (host).</summary>
        public static void Seek(float pos)
        {
            if (I == null || Following) return;
            var c = I.now;
            c.jingle = 0;
            c.pos = pos;
            c.sync = false;
            c.by = World.NoOne;
            if (World.I != null) World.I.S_Radio(c); else I.Apply(c);
        }
    }
}

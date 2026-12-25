using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Voice chat over the game's own connection (no account, no server): listens to the microphone while others are in the
    /// game, cleans it (VoiceClean), packs it (VoiceCodec) and sends it as the local player; what the others say is played by one
    /// VoiceOut each. The microphone is only open in a game with other people in it, or while it is being tested in the options.</summary>
    public class VoiceChat : MonoBehaviour
    {
        static VoiceChat I;
        const int Block = VoiceCodec.Block, Rate = VoiceCodec.Rate;
        /// <summary>The scale of the meter and of the sensitivity in the options (dB).</summary>
        const float Softest = -65f, Loudest = -10f;

        // ------------------------------------------------------------------ what the interface shows
        /// <summary>How loud the microphone is right now, 0..1 on the scale of the sensitivity.</summary>
        public static float Meter { get; private set; }
        /// <summary>The others hear us right now.</summary>
        public static bool Sending { get; private set; }
        /// <summary>The own microphone is switched off (only with the open microphone: the talk key turns it off and on).</summary>
        public static bool MicOff { get; private set; }
        /// <summary>What is wrong with the microphone ("" = nothing).</summary>
        public static string Trouble { get; private set; } = "";
        public const string NoMic = "No microphone found. Plug one in, or allow it in Windows: Settings, Privacy, Microphone.";
        const string NotOpen = "This microphone can't be opened. Is another program using it alone?";
        const string Stalled = "This microphone is open, but no sound arrives. Choose it by its name, or another one.";
        const string Silent = "Nothing comes from this microphone. Is it muted, or blocked in Windows: Settings, Privacy, Microphone?";
        public static bool HasMic => I != null && (I.mic != null || I.fake != null);
        /// <summary>Why nobody can hear us although we want to talk, in two words ("" = they can).</summary>
        public static string Fault => Trouble == NoMic || Trouble == NotOpen || Trouble == Stalled ? "No microphone"
            : Trouble == Silent ? "Mic is silent" : "";
        /// <summary>Music and radio are turned down to this while somebody speaks.</summary>
        public static float Duck { get; private set; } = 1f;
        /// <summary>Seconds a frame takes, smoothed.</summary>
        public static float Frame { get; private set; } = 1f / 60f;
        public enum Trial { Off, Speak, Listen }
        /// <summary>The microphone test in the options: says something back as soon as you pause.</summary>
        public static Trial Testing { get; private set; }

        /// <summary>Other people are in this game.</summary>
        public static bool InCompany => !NetBoot.IsSolo && NetPlayer.Local != null && NetPlayer.All.Count > 1;
        public static bool Live => Options.VoiceOn && InCompany;

        // ------------------------------------------------------------------ the microphone
        AudioClip mic;
        string micName;
        int micAt, micCh;
        float retry, lookT, stallT;
        /// <summary>How often this microphone was opened without a single sample coming out (= which way to open it is next).</summary>
        int stalls;
        int silent;
        string micNote = "";
        /// <summary>The name the microphone was opened with (null = Windows default).</summary>
        string openAs;
        Resampler toRate;
        double micRatio;
        float[] chunk;
        readonly float[] block = new float[Block];
        int blockN;
        readonly VoiceClean clean = new VoiceClean();

        // ------------------------------------------------------------------ what goes out
        readonly VoiceCodec.Encoder enc = new VoiceCodec.Encoder();
        /// <summary>The last blocks, so that the beginning of a word is not lost (newest at `backN` - 1).</summary>
        const int Back = 8;
        readonly float[][] back = new float[Back][];
        long backN;
        readonly float[] packet = new float[VoiceCodec.PacketLen];
        int packetN;
        ushort seq;
        bool firstOut;
        float holdT;

        readonly Dictionary<ulong, VoiceOut> outs = new Dictionary<ulong, VoiceOut>();
        static readonly List<ulong> gone = new List<ulong>();
        readonly List<byte[]> said = new List<byte[]>();
        int saidAt;
        VoiceOut own;
        bool told;

        /// <summary>Tests: this sound instead of a microphone (48 kHz), from its beginning.</summary>
        public static void FakeMic(float[] sound)
        {
            Create();
            I.fake = sound;
            I.fakeAt = 0;
            I.fakeT = 0;
        }

        /// <summary>Tests: what the microphone test plays back.</summary>
        public static VoiceOut Own => I != null ? I.own : null;
        /// <summary>Tests: every packet that goes out.</summary>
        public static Action<byte[]> OnSent;
        float[] fake;
        int fakeAt;
        float fakeT;

        public static void Create()
        {
            if (I != null) return;
            var g = new GameObject("VoiceChat");
            DontDestroyOnLoad(g);
            I = g.AddComponent<VoiceChat>();
            for (int i = 0; i < Back; i++) I.back[i] = new float[Block];
        }

        // ================================================================== the talk key
        /// <summary>Two buttons on the side of the mouse can be the talk key, too.</summary>
        public const int MouseBack = 1000, MouseForward = 1001;

        public static string KeyName(int code)
        {
            if (code == MouseBack) return "Mouse 4";
            if (code == MouseForward) return "Mouse 5";
            var k = (Key)code;
            // (the letter that is printed on this keyboard)
            string s = Keyboard.current != null && k > Key.None && k < Key.OEM1 ? Keyboard.current[k].displayName : null;
            return string.IsNullOrEmpty(s) || s.Length > 12 ? k.ToString() : s.ToUpperInvariant();
        }

        public static string TalkKeyName => KeyName(Options.TalkKey);

        /// <summary>Keys that already do something else in the game.</summary>
        static readonly HashSet<Key> Taken = new HashSet<Key>
        {
            Key.W, Key.A, Key.S, Key.D, Key.E, Key.F, Key.G, Key.H, Key.K, Key.M, Key.N, Key.O, Key.P, Key.Q, Key.R, Key.T, Key.V, Key.X,
            Key.Z, Key.C, Key.Space, Key.Tab, Key.Escape, Key.Enter, Key.LeftShift, Key.LeftCtrl, Key.LeftAlt, Key.Digit1, Key.Digit2,
            Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.LeftWindows, Key.RightWindows,
            Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.PrintScreen,
        };

        /// <summary>The key that was pressed in this frame, to choose the talk key: 0 none, -1 one that is taken, -2 [Esc].</summary>
        public static int PressedKey()
        {
            var m = Mouse.current;
            if (m != null && m.backButton.wasPressedThisFrame) return MouseBack;
            if (m != null && m.forwardButton.wasPressedThisFrame) return MouseForward;
            for (Key k = Key.Space; k < Key.OEM1; k++)
            {
                if (!In.Down(k)) continue;
                if (k == Key.Escape) return -2;
                return Taken.Contains(k) ? -1 : (int)k;
            }
            return 0;
        }

        static bool Typing
        {
            get
            {
                if (UIState.ChatOpen) return true;
                var es = EventSystem.current;
                var o = es != null ? es.currentSelectedGameObject : null;
                return o != null && o.TryGetComponent(out TMP_InputField f) && f.isFocused;
            }
        }

        /// <summary>The talk key is held down.</summary>
        public static bool TalkKeyHeld
        {
            get
            {
                int c = Options.TalkKey;
                var m = Mouse.current;
                if (c == MouseBack) return m != null && m.backButton.isPressed;
                if (c == MouseForward) return m != null && m.forwardButton.isPressed;
                return !Typing && In.Key((Key)c);
            }
        }

        bool talkWas;

        // ================================================================== every frame
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Frame = Mathf.Lerp(Frame, Mathf.Min(dt, 0.05f), 0.05f);
            bool live = Live, want = live || InTest;
            clean.cutNoise = Options.CutNoise;
            clean.evenOut = Options.EvenVoice;
            clean.gain = Options.MicGain;
            bool held = TalkKeyHeld;
            if (live && Options.TalkMode == 1 && held && !talkWas)
            {
                MicOff = !MicOff;
                Sfx.Play(SfxId.Click, 0.4f, MicOff ? 0.8f : 1.2f);
            }
            talkWas = held;
            if (live && !told)
            {
                told = true;
                HUD.Toast(Options.TalkMode == 0 ? "Voice chat: hold [" + TalkKeyName + "] to talk. Microphone: Options, Voice"
                    : "Voice chat is on: your friends hear you. [" + TalkKeyName + "] turns your microphone off", ToastKind.Info);
            }
            if (!InCompany) told = false;

            if (want) Listen(dt);
            else
            {
                CloseMic();
                // (another one was chosen, or one was plugged in)
                if (Trouble.Length > 0 && (micName != Wanted() || (Trouble == NoMic && Devices.Length > 0))) Trouble = "";
            }
            if (mic == null && fake == null && Sending) End();
            // (long enough for three ways of opening it)
            waitT = Testing == Trial.Speak && blocksIn == 0 ? waitT + dt : 0;
            if (waitT > 9f) GiveUp();
            float loud = want && Testing != Trial.Listen ? Scale(clean.Loud) : 0;
            Meter = Mathf.MoveTowards(Meter, loud, dt * (loud > Meter ? 9f : 1.8f));
            Others(dt);
            PlayBack();
        }

        static float Scale(float db) => Mathf.InverseLerp(Softest, Loudest, db);

        // ================================================================== listening
        void Listen(float dt)
        {
            if (fake != null)
            {
                fakeT += dt;
                for (int to = (int)(fakeT * Rate); fakeAt < to; fakeAt++) Take(fakeAt < fake.Length ? fake[fakeAt] : 0f);
                return;
            }
            // (automated tests bring their own sound and never listen to the room they run in)
            if (Boot.HasArg("test")) return;
            if (mic == null)
            {
                retry -= dt;
                if (retry <= 0) OpenMic();
                return;
            }
            lookT -= dt;
            if (lookT <= 0)
            {
                lookT = 1.5f;
                bool other = micName != Wanted(), dead = !Microphone.IsRecording(openAs);
                if (other || dead)
                {
                    CloseMic();
                    if (other) stalls = 0;
                    if (dead && !other) (Trouble, retry) = (NotOpen, 2.5f);
                    return;
                }
            }
            int now = Microphone.GetPosition(openAs), len = mic.samples;
            // (the game stood still for longer than the buffer: start again from here)
            if (dt > 0.7f) micAt = now;
            int due = (now - micAt + len) % len, frames = chunk.Length / micCh;
            stallT = due == 0 ? stallT + dt : 0;
            if (stallT > 1.5f)
            {
                // open, but nothing comes: once more in another way (see OpenMic)
                Debug.Log("[TF] Microphone: open, but no sound arrives");
                CloseMic();
                stalls++;
                Trouble = Stalled;
                return;
            }
            while (due >= frames)
            {
                mic.GetData(chunk, micAt);
                micAt = (micAt + frames) % len;
                due -= frames;
                bool sound = false;
                for (int i = 0; i < chunk.Length; i++) sound |= chunk[i] != 0f;
                // (every microphone hisses a little: nothing but zeros means that something keeps the sound from us)
                silent = sound ? 0 : silent + frames;
                Trouble = silent > mic.frequency * 3 ? Silent : micNote;
                for (int i = 0; i < frames; i++)
                {
                    float v = 0;
                    for (int c = 0; c < micCh; c++) v += chunk[i * micCh + c];
                    v /= micCh;
                    if (toRate == null) { Take(v); continue; }
                    toRate.Push(v);
                    while (toRate.Pull(micRatio, out float y)) Take(y);
                }
            }
        }

        static string[] devices = Array.Empty<string>();
        static float devicesT = -9f;

        /// <summary>Every microphone Windows knows (looked up once a second at most).</summary>
        public static string[] Devices
        {
            get
            {
                if (Time.unscaledTime - devicesT < 1f) return devices;
                devicesT = Time.unscaledTime;
                return devices = Microphone.devices;
            }
        }

        /// <summary>The chosen microphone if it is plugged in, else the one Windows prefers (null).</summary>
        static string Wanted() => !string.IsNullOrEmpty(Options.MicDevice) && Array.IndexOf(Devices, Options.MicDevice) >= 0
            ? Options.MicDevice : null;

        void OpenMic()
        {
            retry = 2.5f;
            if (Devices.Length == 0)
            {
                Trouble = NoMic;
                return;
            }
            micName = Wanted();
            // (second try: the Windows default by its name; third: with the rate that every device knows)
            string by = stalls % 3 == 1 && micName == null ? Devices[0] : micName;
            Microphone.GetDeviceCaps(by, out int min, out int max);
            int rate = max <= 0 ? Rate : Mathf.Clamp(Rate, min, max);
            if (stalls % 3 == 2) rate = max <= 0 ? 44100 : max;
            mic = Microphone.Start(by, true, 1, rate);
            openAs = by;
            Debug.Log("[TF] Microphone: " + (by ?? "Windows default") + " (" + min + " to " + max + " Hz), "
                + (mic != null ? "open with " + mic.frequency + " Hz, " + mic.channels + " channels" : "can't be opened"));
            if (mic == null)
            {
                Trouble = NotOpen;
                return;
            }
            // a headset over Bluetooth switches to telephone quality as soon as its microphone is used
            micNote = mic.frequency < 32000 ? "This microphone only has telephone quality (" + mic.frequency / 1000
                + " kHz). Bluetooth headsets do that: a cable or USB microphone is much clearer." : "";
            micCh = Mathf.Max(1, mic.channels);
            chunk = new float[240 * micCh];
            micAt = silent = 0;
            stallT = 0;
            lookT = 1.5f;
            toRate = mic.frequency == Rate ? null : new Resampler(mic.frequency, Rate);
            micRatio = mic.frequency / (double)Rate;
        }

        void CloseMic()
        {
            if (Sending) End();
            blockN = 0;
            if (mic == null) return;
            Microphone.End(openAs);
            Destroy(mic);
            mic = null;
            retry = 0;
        }

        void OnDestroy()
        {
            if (mic != null) Microphone.End(openAs);
            if (I == this) I = null;
        }

        void Take(float v)
        {
            block[blockN++] = v;
            if (blockN < Block) return;
            blockN = 0;
            clean.Run(block);
            Array.Copy(block, back[backN % Back], Block);
            backN++;
            Decide();
        }

        // ================================================================== does this block go out?
        void Decide()
        {
            const float Sec = Block / (float)Rate;
            bool open;
            if (Testing == Trial.Speak)
            {
                Record(Sec);
                return;
            }
            if (Testing == Trial.Listen || !Live) open = false;
            else if (Options.TalkMode == 0) open = TalkKeyHeld;
            else open = !MicOff && Heard(Options.MicSense);
            holdT = open ? Options.TalkMode == 0 ? 0.12f : 0.45f : holdT - Sec;
            if (holdT <= 0)
            {
                if (Sending) End(true);
            }
            else if (!Sending) Begin();
            else Add(back[(backN - 1) % Back]);
        }

        /// <summary>Somebody speaks into it, loud enough. While the others are talking it has to be louder: it is probably them, out of the
        /// speakers.</summary>
        bool Heard(float sense)
        {
            float need = Mathf.Lerp(Loudest, Softest, sense);
            if (Testing == Trial.Off && AnyTalking) need += 9f;
            return clean.Speech && clean.Loud > need;
        }

        void Begin()
        {
            Sending = true;
            firstOut = true;
            packetN = 0;
            // from a moment before the voice was noticed, faded in
            int early = (int)Math.Min(backN - 2, Options.TalkMode == 0 && Testing == Trial.Off ? 2 : 5);
            if (early < 0) early = 0;
            if (backN > early + 1) enc.Prime(back[(backN - early - 2) % Back], 0);
            for (int i = early; i >= 0; i--) Add(back[(backN - 1 - i) % Back], i == early ? 1 : 0);
        }

        /// <summary>fade: 1 = in, -1 = out, -2 = silence.</summary>
        void Add(float[] b, int fade = 0, bool last = false)
        {
            for (int i = 0; i < Block; i++)
            {
                float k = i / (float)Block, g = fade == 0 ? 1f : fade == 1 ? k : fade == -1 ? 1f - k : 0f;
                packet[packetN++] = b[i] * g * g * (3f - 2f * g);
            }
            if (packetN < packet.Length) return;
            packetN = 0;
            var d = enc.Pack(packet, 0, seq++, firstOut, last);
            firstOut = false;
            if (Testing == Trial.Speak) { said.Add(d); return; }
            OnSent?.Invoke(d);
            if (NetPlayer.Local == null) return;
            NetPlayer.Local.SendVoice(d);
            // (the end goes out twice: whoever misses it waits a second for more)
            if (last) NetPlayer.Local.SendVoice(d);
        }

        readonly float[] turned = new float[Block];

        /// <summary>The last word. more = a block that hasn't gone out yet is there to fade; else the last one runs backwards into silence
        /// (starts where it ended, so nothing clicks).</summary>
        void End(bool more = false)
        {
            // one block fades out, and one or two of silence bring the packet to its end
            var b = back[(backN + Back - 1) % Back];
            if (!more)
            {
                for (int i = 0; i < Block; i++) turned[i] = b[Block - 1 - i];
                b = turned;
            }
            Add(b, -1);
            if (packetN == 0) Add(b, -2);
            Add(b, -2, true);
            Sending = false;
            holdT = 0;
            if (Testing != Trial.Speak) return;
            Judge();
            Testing = Trial.Listen;
            saidAt = 0;
        }

        // ================================================================== the test in the options
        public static void Test(bool on)
        {
            Create();
            if (InTest == on) return;
            if (on && Sending) I.End();
            I.said.Clear();
            I.holdT = I.trialT = I.pauseT = I.waitT = 0;
            I.loudest = -99f;
            I.blocksIn = I.blocksOpen = 0;
            Opens = false;
            Verdict = "";
            Sending = false;
            Testing = on ? Trial.Speak : Trial.Off;
            if (I.own == null) return;
            I.own.Silence();
            I.own.PeakL = I.own.PeakR = 0;
        }

        static bool InTest => Testing != Trial.Off;

        /// <summary>The button of the test: record, play it back, stop.</summary>
        public static void NextTrial()
        {
            if (Testing == Trial.Speak && Sending) I.End();
            else if (Testing == Trial.Speak) I.GiveUp();
            else Test(Testing == Trial.Off);
        }

        /// <summary>Not a single sample came: there is nothing to play, but a reason to give.</summary>
        void GiveUp()
        {
            Judge();
            Testing = Trial.Off;
        }

        /// <summary>What the last test found ("" = none yet), and is that a problem?</summary>
        public static string Verdict { get; private set; } = "";
        public static bool VerdictBad { get; private set; }
        /// <summary>The voice would go out right now (the test records the rest, too, so that there is always something to hear).</summary>
        public static bool Opens { get; private set; }
        float trialT, pauseT, loudest, waitT;
        int blocksIn, blocksOpen;

        /// <summary>The test records everything from the start, until a pause after the first words or for eight seconds.</summary>
        void Record(float sec)
        {
            Opens = Heard(Options.TalkMode == 1 ? Options.MicSense : 0.8f);
            blocksIn++;
            if (Opens) blocksOpen++;
            loudest = Mathf.Max(loudest, clean.Loud);
            trialT += sec;
            pauseT = Opens ? 0 : pauseT + sec;
            if (!Sending) Begin();
            else if (trialT > 8f || (blocksOpen > 20 && pauseT > 1.2f)) End(true);
            else Add(back[(backN - 1) % Back]);
        }

        void Judge()
        {
            Opens = false;
            bool nothing = Trouble == Silent || Trouble == Stalled || loudest < -62f, shut = Options.TalkMode == 1 && blocksOpen < 10;
            VerdictBad = nothing || shut;
            Verdict = nothing ? "Hardly anything came from this microphone. Choose another one, or turn up its volume."
                : shut ? "You were too quiet for the knob, so the others would hear nothing: drag it to the left."
                : "Did that sound clear? Then you are all set.";
            Debug.Log("[TF] Microphone test: " + (string.IsNullOrEmpty(micName) ? "Windows default" : micName) + ", "
                + (mic != null ? mic.frequency + " Hz, " + micCh + " channels, " : "") + trialT.ToString("F1") + " s, loudest "
                + loudest.ToString("F0") + " dB, turned up by " + clean.Lift.ToString("F0") + " dB, heard " + blocksOpen + " of " + blocksIn
                + " blocks, " + said.Count + " packets");
        }

        void PlayBack()
        {
            if (Testing != Trial.Listen) return;
            if (own == null)
            {
                own = VoiceOut.Create(transform);
                own.recorded = true;
            }
            // (in small portions, as it would come in from the others)
            while (saidAt < said.Count && own.Waiting < 0.3f) own.Receive(said[saidAt++]);
            // (loud enough to judge it, however quiet the game is set)
            own.Place(0f, Mathf.Max(0.5f, Volume));
            if (saidAt < said.Count || own.Active) return;
            said.Clear();
            Testing = Trial.Off;
            Debug.Log("[TF] Microphone test played back: peak " + Mathf.Max(own.PeakL, own.PeakR).ToString("F2") + ", "
                + AudioSettings.outputSampleRate + " Hz");
        }

        // ================================================================== the others
        /// <summary>A packet from another player has arrived.</summary>
        public static void Receive(NetPlayer from, byte[] d)
        {
            if (I == null || !Options.VoiceOn || from == null || from.IsOwner || VolumeOf(from.PlayerName) <= 0f) return;
            if (!I.outs.TryGetValue(from.OwnerClientId, out var o) || o == null)
                I.outs[from.OwnerClientId] = o = VoiceOut.Create(I.transform);
            o.Receive(d);
        }

        public static VoiceOut OutOf(ulong id) => I != null && I.outs.TryGetValue(id, out var o) ? o : null;
        public static bool Talking(ulong id) { var o = OutOf(id); return o != null && o.Talking; }

        static bool AnyTalking
        {
            get
            {
                foreach (var o in I.outs.Values) if (o != null && o.Talking) return true;
                return false;
            }
        }

        /// <summary>How loud voices are. They follow the master volume only half the way: who turns a loud game down still wants to
        /// understand their friends.</summary>
        static float Volume => Mathf.Sqrt(Options.MasterVol) * Options.VoiceVol;

        void Others(float dt)
        {
            var cam = PlayerController.Cam;
            bool any = false;
            gone.Clear();
            foreach (var kv in outs)
            {
                var p = NetPlayer.Get(kv.Key);
                var o = kv.Value;
                if (p == null || o == null)
                {
                    gone.Add(kv.Key);
                    continue;
                }
                if (!Options.VoiceOn) o.Silence();
                if (!o.Active) continue;
                any |= o.Talking;
                var to = cam != null ? cam.transform.InverseTransformPoint(p.EyePos) : Vector3.zero;
                float far = to.magnitude, near = 1f, side = 0f;
                if (Options.HearMode == 1) near = Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(6f, 45f, far));
                else if (Options.HearMode == 2) near = 1f - Mathf.InverseLerp(6f, 30f, far);
                // (somebody right in front of your nose has no side)
                if (Options.HearMode != 0 && far > 0.1f) side = to.x / far * Mathf.InverseLerp(0.6f, 2f, far);
                o.Place(side, near * Volume * VolumeOf(p.PlayerName));
                if (o.Talking && o.Level > 0.02f && p.rig != null) p.rig.talkT = Mathf.Max(p.rig.talkT, 0.15f);
            }
            foreach (var id in gone)
            {
                if (outs[id] != null) Destroy(outs[id].gameObject);
                outs.Remove(id);
            }
            float duck = InTest ? 0.12f : any && Options.DuckMusic ? 0.35f : 1f;
            Duck = Mathf.MoveTowards(Duck, duck, dt * (duck < Duck ? 3f : 0.8f));
        }

        // ------------------------------------------------------------------ how loud each friend is (kept by name)
        static readonly Dictionary<string, float> volumes = new Dictionary<string, float>();

        public static float VolumeOf(string name)
        {
            if (!volumes.TryGetValue(name, out float v)) volumes[name] = v = PlayerPrefs.GetFloat("voice of " + name, 1f);
            return v;
        }

        public static void SetVolume(string name, float v)
        {
            volumes[name] = v;
            if (!Boot.HasArg("test")) PlayerPrefs.SetFloat("voice of " + name, v);
        }
    }
}

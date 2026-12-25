using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TF
{
    /// <summary>Voice chat: the codec, the microphone test, a bad connection, the options tab, two players talking. No test ever opens a
    /// real microphone: a made-up voice speaks instead (or -tf_wav file: 48 kHz, mono, 16 bit).</summary>
    public static partial class TestBot
    {
        static bool voiceBad;

        /// <summary>The settings of whoever owns this PC don't count in here.</summary>
        static void VoiceDefaults()
        {
            Options.MasterVol = Options.VoiceVol = Options.MicGain = 1f;
            Options.MicSense = 0.6f;
            Options.TalkMode = 0;
            Options.TalkKey = (int)Key.B;
            Options.HearMode = 1;
            Options.VoiceOn = Options.CutNoise = Options.EvenVoice = Options.DuckMusic = true;
            Options.MicDevice = "";
            // (tests are silent, and nothing can be measured in silence: -60 dB is there, but nobody hears it)
            if (AudioListener.volume < Hush) AudioListener.volume = Hush;
        }

        const float Hush = 0.001f;

        static void VoiceCheck(bool ok, string what)
        {
            Log((ok ? "ok    " : "WRONG ") + what);
            if (!ok) voiceBad = true;
        }

        /// <summary>A few sentences at 48 kHz, half a second of silence before them.</summary>
        static float[] Speech(int seed, float seconds)
        {
            var o = new List<float>(new float[VoiceCodec.Rate / 2]);
            string file = Boot.Arg("wav", "");
            if (file.Length > 0 && File.Exists(file))
            {
                var b = File.ReadAllBytes(file);
                for (int i = 44; i + 1 < b.Length && o.Count < seconds * VoiceCodec.Rate; i += 2)
                    o.Add(BitConverter.ToInt16(b, i) / 32768f);
                return o.ToArray();
            }
            string[] say =
            {
                "The big tank in the back is full of algae again.", "Can you bring me the brush and the long hose?",
                "Watch out, the piranha is looking at your fingers!", "I think we are done here, let's go home.",
            };
            var throat = SynthVoice.Of(seed);
            for (int k = seed; o.Count < seconds * VoiceCodec.Rate; k++)
            {
                var up = new Resampler(22050, VoiceCodec.Rate);
                foreach (float v in SynthVoice.Render(say[k % say.Length], throat))
                {
                    up.Push(v * 0.5f);
                    while (up.Pull(22050.0 / VoiceCodec.Rate, out float y)) o.Add(y);
                }
                o.AddRange(new float[VoiceCodec.Rate / 3]);
            }
            return o.ToArray();
        }

        static void SaveWav(string name, float[] x, int n, int rate)
        {
            using (var w = new BinaryWriter(File.Create(Path.Combine(Boot.ShotDir, name + ".wav"))))
            {
                byte[] Id(string s) => System.Text.Encoding.ASCII.GetBytes(s);
                w.Write(Id("RIFF"));
                w.Write(36 + n * 2);
                w.Write(Id("WAVEfmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(rate);
                w.Write(rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(Id("data"));
                w.Write(n * 2);
                for (int i = 0; i < n; i++) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(x[i] * 32767f), -32767, 32767));
            }
        }

        /// <summary>How well the loudness of what was heard follows what was said (1 = the same sentence), whatever the delay.</summary>
        static float SameWords(float[] said, float[] heard, int n, int heardRate)
        {
            float[] Env(float[] x, int len, int rate)
            {
                int step = rate / 50;
                var e = new float[len / step];
                for (int i = 0; i < e.Length; i++)
                {
                    float s = 0;
                    for (int j = 0; j < step; j++) s += x[i * step + j] * x[i * step + j];
                    e[i] = Mathf.Sqrt(s / step);
                }
                return e;
            }
            float[] a = Env(said, said.Length, VoiceCodec.Rate), b = Env(heard, n, heardRate);
            // two seconds at a time: a computer that stood still for a moment shifts the rest of the sentence, but changes no word
            const int Part = 100;
            double sum = 0, all = 0;
            for (int at = 0; at < b.Length; at += Part)
            {
                int end = Mathf.Min(b.Length, at + Part);
                double best = 0, loud = 0;
                for (int i = at; i < end; i++) loud += b[i] * b[i];
                for (int lag = -400; lag < 400; lag++)
                {
                    double ab = 0, aa = 0;
                    for (int i = at; i < end; i++)
                    {
                        float p = i + lag >= 0 && i + lag < a.Length ? a[i + lag] : 0f;
                        ab += p * b[i];
                        aa += p * p;
                    }
                    if (aa > 0 && loud > 0) best = Math.Max(best, ab / Math.Sqrt(aa * loud));
                }
                sum += best * loud;
                all += loud;
            }
            return all > 0 ? (float)(sum / all) : 0f;
        }

        /// <summary>The biggest jump between two samples next to each other, against the loudest sample: a click stands out.</summary>
        static float Jump(float[] x, int n)
        {
            float top = 0.001f, jump = 0;
            for (int i = 1; i < n; i++)
            {
                top = Mathf.Max(top, Mathf.Abs(x[i]));
                jump = Mathf.Max(jump, Mathf.Abs(x[i] - x[i - 1]));
            }
            return jump / top;
        }

        public static IEnumerator VoiceTest()
        {
            string what = Boot.Arg("what", "all");
            VoiceDefaults();
            Options.Name = "VoiceVera";
            Options.Char = TestChar(1);
            if (what == "all" || what == "sound") yield return VoiceSound();
            if (what == "all" || what == "pages") yield return VoicePages();
            yield return Finish(voiceBad ? "VOICE FAIL" : "VOICE OK");
        }

        static IEnumerator VoiceSound()
        {
            // 1. the codec inside the game: same bits, same sound
            var x = Speech(2, 6f);
            var enc = new VoiceCodec.Encoder();
            var dec = new VoiceCodec.Decoder();
            var part = new float[VoiceCodec.PacketLen];
            double sig = 0, err = 0;
            int bytes = 0, packets = 0;
            var all = new List<byte[]>();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int at = 0; at + part.Length <= x.Length; at += part.Length)
            {
                var d = enc.Pack(x, at, (ushort)packets++, at == 0, at + part.Length * 2 > x.Length);
                all.Add(d);
                bytes += d.Length;
                dec.Unpack(d, part);
                if (at == 0) continue;
                for (int i = 0; i < part.Length; i++)
                {
                    float w = x[at + i - VoiceCodec.Block], e = part[i] - w;
                    sig += w * w;
                    err += e * e;
                }
            }
            double db = 10 * Math.Log10(sig / err), sec = packets * part.Length / (double)VoiceCodec.Rate;
            VoiceCheck(db > 18, "codec: error " + db.ToString("F1") + " dB below the voice, " + (bytes * 8 / sec / 1000).ToString("F0")
                + " kbit/s, " + (watch.Elapsed.TotalMilliseconds / sec).ToString("F1") + " ms of work per second");

            // 2. a bad connection: every tenth packet lost, the others up to 60 ms late
            var o = VoiceOut.Create(null);
            int rate = AudioSettings.outputSampleRate;
            o.Tape = new float[rate * 12];
            o.Place(0f, 1f);
            var rng = new System.Random(4);
            var due = new List<(float t, byte[] d)>();
            for (int i = 0; i < all.Count; i++)
                if (i == 0 || i == all.Count - 1 || rng.NextDouble() > 0.1)
                    due.Add((i * VoiceCodec.PacketLen / (float)VoiceCodec.Rate + (float)rng.NextDouble() * 0.06f, all[i]));
            float t0 = Time.unscaledTime;
            int given = 0;
            while (given < due.Count)
            {
                while (given < due.Count && Time.unscaledTime - t0 >= due[given].t) o.Receive(due[given++].d);
                yield return null;
            }
            yield return new WaitForSeconds(0.8f);
            float same = SameWords(x, o.Tape, o.TapeN, rate);
            SaveWav("bad_said", x, x.Length, VoiceCodec.Rate);
            SaveWav("bad_heard", o.Tape, o.TapeN, rate);
            VoiceCheck(o.Lost > 10 && same > 0.9f && !o.Active, "bad line: " + o.Came + " packets came, " + o.Lost
                + " lost and covered, ran dry " + o.Dry + " times, same words " + same.ToString("F3")
                + ", biggest jump " + Jump(o.Tape, o.TapeN).ToString("F2")
                + " (said " + Jump(x, x.Length).ToString("F2") + "), " + rate + " Hz");
            float top = 0;
            for (int i = 0; i < o.TapeN; i++) top = Mathf.Max(top, Mathf.Abs(o.Tape[i]));
            float l = o.PeakL / AudioListener.volume, r = o.PeakR / AudioListener.volume;
            VoiceCheck(Mathf.Abs(l / top - 1f) < 0.05f && Mathf.Abs(r / top - 1f) < 0.05f, "both speakers get it as loud as it is: "
                + top.ToString("F2") + " becomes " + l.ToString("F2") + " and " + r.ToString("F2"));
            UnityEngine.Object.Destroy(o.gameObject);

            // 3. the microphone test of the options: whatever is said comes back, all the way to the speakers
            Options.MusicVol = Options.SfxVol = 0;
            yield return new WaitForSeconds(0.5f);
            var y = Speech(1, 3f);
            yield return MicTrial("a voice", y, 0, 0.6f, 0f);
            VoiceCheck(trialSame > 0.85f && !VoiceChat.VerdictBad, "microphone test plays it back by itself");
            var soft = new float[y.Length];
            for (int i = 0; i < y.Length; i++) soft[i] = y[i] * 0.08f;
            yield return MicTrial("a quiet voice, the game turned down", soft, 1, 0.62f, 0f, 0.2f);
            VoiceCheck(trialSame > 0.8f && !VoiceChat.VerdictBad, "a quiet voice comes back loud enough");
            yield return MicTrial("the knob too far right, PLAY BACK pressed", soft, 1, 0.1f, 2.5f);
            VoiceCheck(trialSame > 0.8f && VoiceChat.VerdictBad, "it still plays, and says: " + VoiceChat.Verdict);
            VoiceChat.FakeMic(new float[1]);
            VoiceChat.Test(true);
            yield return WaitFor(() => VoiceChat.Testing == VoiceChat.Trial.Listen, 12f);
            yield return WaitFor(() => VoiceChat.Testing == VoiceChat.Trial.Off, 12f);
            bool over = VoiceChat.Testing == VoiceChat.Trial.Off;
            VoiceCheck(over && VoiceChat.VerdictBad, "a dead microphone is called one: " + VoiceChat.Verdict);
            // a microphone that is open and delivers nothing at all (in a test the real one stays closed)
            VoiceChat.FakeMic(null);
            VoiceChat.NextTrial();
            yield return new WaitForSeconds(0.5f);
            bool waits = VoiceChat.Testing == VoiceChat.Trial.Speak;
            yield return WaitFor(() => VoiceChat.Testing == VoiceChat.Trial.Off, 12f);
            over = VoiceChat.Testing == VoiceChat.Trial.Off;
            VoiceCheck(waits && over && VoiceChat.VerdictBad, "no sound at all: gives up and says so");
            VoiceChat.Test(false);
        }

        static float trialSame;

        /// <summary>One round of the microphone test. press = the button is pressed after so many seconds (0 = not at all).</summary>
        static IEnumerator MicTrial(string what, float[] x, int mode, float sense, float press, float master = 0.8f)
        {
            Options.TalkMode = mode;
            Options.MicSense = sense;
            Options.MasterVol = master;
            VoiceChat.FakeMic(x);
            VoiceChat.NextTrial();
            if (press > 0)
            {
                yield return new WaitForSeconds(press);
                VoiceChat.NextTrial();
            }
            yield return WaitFor(() => VoiceChat.Testing == VoiceChat.Trial.Listen && VoiceChat.Own != null, 12f);
            trialSame = 0;
            var own = VoiceChat.Own;
            if (own == null || VoiceChat.Testing != VoiceChat.Trial.Listen) yield break;
            int rate = AudioSettings.outputSampleRate;
            own.Tape = new float[rate * 10];
            own.TapeN = 0;
            // (what really leaves the game: the listener's mix, after everything else)
            float outTop = 0, t0 = Time.unscaledTime;
            var mix = new float[1024];
            while (VoiceChat.Testing == VoiceChat.Trial.Listen && Time.unscaledTime - t0 < 12f)
            {
                AudioListener.GetOutputData(mix, 0);
                foreach (float v in mix) outTop = Mathf.Max(outTop, Mathf.Abs(v));
                yield return null;
            }
            trialSame = SameWords(x, own.Tape, own.TapeN, rate);
            float peak = own.PeakL / AudioListener.volume;
            outTop /= AudioListener.volume;
            VoiceCheck(peak > 0.12f && outTop > peak * 0.4f, what + ": same words " + trialSame.ToString("F3") + ", as loud as "
                + peak.ToString("F2") + ", at the speakers " + outTop.ToString("F2"));
        }

        static IEnumerator VoicePages()
        {
            Session.Host(8, false);
            yield return WaitGame();
            VoiceCheck(!VoiceChat.Live && !VoiceChat.HasMic, "alone: the microphone stays closed");
            Menus.ShowOptions(3);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("vo0_hold");
            var page = UnityEngine.Object.FindFirstObjectByType<VoicePage>();
            // choosing the key: one that is taken, then a free one, then [Esc]
            page.AskKey();
            yield return PressKey(Key.E, 0.3f);
            yield return Boot.Shot("vo1_taken");
            bool still = VoicePage.WantsKeys && Options.TalkKey == (int)Key.B;
            yield return PressKey(Key.J, 0.3f);
            VoiceCheck(still && Options.TalkKey == (int)Key.J && !VoicePage.WantsKeys, "[E] is refused, [J] is taken as the talk key");
            page.AskKey();
            yield return PressKey(Key.Escape, 0.3f);
            VoiceCheck(Options.TalkKey == (int)Key.J && Menus.ScreenName == "Options", "[Esc] keeps the key and the page");
            Options.TalkKey = (int)Key.B;
            // the test runs: meter, open microphone with its knob
            Options.TalkMode = 1;
            Menus.ShowOptions(3);
            VoiceChat.FakeMic(Speech(1, 5f));
            VoiceChat.Test(true);
            yield return WaitFor(() => VoiceChat.Sending && VoiceChat.Meter > 0.5f, 6f);
            yield return Boot.Shot("vo2_open");
            VoiceCheck(VoiceChat.Sending, "the test hears the voice, meter at " + VoiceChat.Meter.ToString("F2"));
            Menus.Hide();
            yield return null;
            VoiceCheck(VoiceChat.Testing == VoiceChat.Trial.Off, "leaving the page ends the test");
            VoiceChat.FakeMic(null);
            Options.TalkMode = 0;
            Options.VoiceOn = false;
            Menus.ShowOptions(3);
            yield return new WaitForSeconds(0.8f);
            yield return Boot.Shot("vo3_off");
            Options.VoiceOn = true;
            Menus.ShowOptions(1);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("vo4_audio");
            Menus.ShowOptions(2);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("vo5_controls");
            Menus.ShowHelp();
            yield return new WaitForSeconds(0.6f);
            yield return Boot.Shot("vo6_help");
            Menus.Hide();
        }

        // ================================================================== two players
        static int voiceSent, voiceBytes;

        static void CountVoice()
        {
            voiceSent = voiceBytes = 0;
            VoiceChat.OnSent = d =>
            {
                voiceSent++;
                voiceBytes += d.Length;
            };
        }

        static NetPlayer Friend()
        {
            foreach (var p in NetPlayer.All) if (!p.IsOwner) return p;
            return null;
        }

        /// <summary>Waits until the friend talks, listens to the end, says what arrived.</summary>
        static IEnumerator HearFriend(string shot, float[] said, string file)
        {
            VoiceOut o = null;
            yield return WaitFor(() => (o = VoiceChat.OutOf(Friend().OwnerClientId)) != null && o.Talking, 60f);
            if (o == null)
            {
                VoiceCheck(false, "nobody spoke");
                yield break;
            }
            int rate = AudioSettings.outputSampleRate;
            o.TapeN = 0;
            o.Tape = new float[rate * 14];
            o.PeakL = o.PeakR = 0;
            yield return new WaitForSeconds(1.2f);
            yield return Boot.Shot(shot);
            float duck = VoiceChat.Duck, quiet = 0;
            while (quiet < 1.2f)
            {
                quiet = o.Talking ? 0 : quiet + Time.deltaTime;
                yield return null;
            }
            float same = SameWords(said, o.Tape, o.TapeN, rate);
            SaveWav(file, o.Tape, o.TapeN, rate);
            float jump = Jump(o.Tape, o.TapeN), had = Jump(said, said.Length);
            VoiceCheck(jump < had * 1.4f + 0.03f, "no clicks: biggest jump " + jump.ToString("F2") + " (said " + had.ToString("F2") + ")");
            VoiceCheck(same > 0.8f && o.Came > 100, "heard " + Friend().PlayerName + ": " + o.Came + " packets, " + o.Lost
                + " lost, ran dry " + o.Dry + " times, same words " + same.ToString("F3") + ", music at " + duck.ToString("F2")
                + " meanwhile");
            float l = o.PeakL / AudioListener.volume, r = o.PeakR / AudioListener.volume;
            VoiceCheck(r > l * 1.15f && l > r * 0.4f, "they stand on the right: left " + l.ToString("F2") + ", right " + r.ToString("F2"));
        }

        /// <summary>Look so that the friend stands to the right, still in the picture.</summary>
        static IEnumerator FriendRight()
        {
            var me = PlayerController.I.transform.position;
            var d = Flat(Friend().transform.position - me);
            yield return LookFrom(me, me + Quaternion.Euler(0, -32f, 0) * d.normalized * 4f + Vector3.up * 1.6f);
        }

        const float VoiceLen = 7f;

        public static IEnumerator VoiceHost()
        {
            VoiceDefaults();
            Options.Name = "HostHank";
            Options.Char = TestChar(0);
            Session.Delete(8);
            Session.Host(8, true);
            yield return WaitGame();
            CountVoice();
            yield return WaitFor(() => NetPlayer.All.Count > 1, 60f);
            yield return new WaitForSeconds(2f);
            HUD.CloseAllPopups();
            var stand = World.I.root.TransformPoint(World.I.info.spawns[0]);
            yield return LookFrom(stand, stand + Vector3.forward * 3f + Vector3.up * 1.6f);
            // (the guest waves as soon as they are in place)
            yield return WaitFor(() => Friend() != null && Friend().emote == 1, 40f);
            // 1. the key isn't held: nothing goes out
            var mine = Speech(1, VoiceLen);
            VoiceChat.FakeMic(mine);
            yield return new WaitForSeconds(3f);
            VoiceCheck(voiceSent == 0 && !VoiceChat.Sending, "key not held: " + voiceSent + " packets sent");
            // (a moment of silence: starting again in the middle of a word would be a click of the test's own making)
            VoiceChat.FakeMic(new float[1]);
            yield return new WaitForSeconds(0.4f);
            // 2. hold it and talk
            VoiceChat.FakeMic(mine);
            In.FakeHold = Key.B;
            yield return new WaitForSeconds(2f);
            yield return FriendRight();
            yield return Boot.Shot("vh0_talk");
            VoiceCheck(VoiceChat.Sending, "key held: sending");
            yield return new WaitForSeconds(VoiceLen - 2f);
            In.FakeHold = Key.None;
            yield return new WaitForSeconds(0.5f);
            VoiceCheck(!VoiceChat.Sending && voiceSent > 200, "let go: " + voiceSent + " packets, " + (voiceBytes / Mathf.Max(1, voiceSent))
                + " bytes each");
            // 3. the guest answers with an open microphone
            yield return HearFriend("vh1_hears", Speech(2, VoiceLen), "host_heard");
            // 4. the guest has muted us: talk once more
            yield return new WaitForSeconds(5f);
            VoiceChat.FakeMic(mine);
            In.FakeHold = Key.B;
            yield return new WaitForSeconds(4f);
            In.FakeHold = Key.None;
            yield return new WaitForSeconds(6f);
            VoiceChat.OnSent = null;
            yield return Finish(voiceBad ? "VOICEHOST FAIL" : "VOICEHOST OK");
        }

        public static IEnumerator VoiceJoin()
        {
            VoiceDefaults();
            Options.Name = "ClientCleo";
            Options.Char = TestChar(2);
            yield return new WaitForSeconds(12f);
            Session.Join("127.0.0.1");
            yield return WaitGame(40);
            CountVoice();
            yield return WaitFor(() => Friend() != null, 20f);
            yield return new WaitForSeconds(3f);
            HUD.CloseAllPopups();
            var stand = World.I.root.TransformPoint(World.I.info.spawns[0]) + Vector3.forward * 2.6f;
            yield return LookFrom(stand, stand - Vector3.forward);
            yield return WaitFor(() => (Friend().transform.position - (stand - Vector3.forward * 2.6f)).magnitude < 0.5f, 20f);
            yield return FriendRight();
            NetPlayer.Local.emote = 1;
            yield return HearFriend("vj0_hears", Speech(1, VoiceLen), "guest_heard");
            NetPlayer.Local.emote = 0;
            // answer with an open microphone: only the voice goes out, not the pauses
            Options.TalkMode = 1;
            VoiceChat.FakeMic(Speech(2, VoiceLen));
            voiceSent = 0;
            yield return new WaitForSeconds(2.5f);
            yield return Boot.Shot("vj1_open");
            yield return new WaitForSeconds(VoiceLen + 1.5f);
            VoiceCheck(voiceSent > 150 && !VoiceChat.Sending, "open microphone: " + voiceSent + " packets, closed after the last word");
            yield return PressKey(Key.B, 0.1f);
            In.FakeHold = Key.B;
            yield return new WaitForSeconds(0.2f);
            In.FakeHold = Key.None;
            yield return new WaitForSeconds(0.3f);
            VoiceCheck(VoiceChat.MicOff, "[B] switches the open microphone off");
            yield return Boot.Shot("vj2_micoff");
            // louder, then muted
            Phone.Open();
            Phone.I.GoPublic(8); // (Crew)
            yield return new WaitForSeconds(1f);
            yield return Boot.Shot("vj3_crew");
            VoiceChat.SetVolume(Friend().PlayerName, 0f);
            yield return new WaitForSeconds(0.4f);
            yield return Boot.Shot("vj4_muted");
            var o = VoiceChat.OutOf(Friend().OwnerClientId);
            int came = o != null ? o.Came : 0;
            yield return new WaitForSeconds(9f);
            VoiceCheck(o != null && o.Came == came, "muted: nothing of them arrives");
            VoiceChat.SetVolume(Friend().PlayerName, 1f);
            Log(voiceBad ? "VOICEJOIN FAIL" : "VOICEJOIN OK");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}

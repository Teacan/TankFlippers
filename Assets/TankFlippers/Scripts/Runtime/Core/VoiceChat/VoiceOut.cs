using System;
using UnityEngine;

namespace TF
{
    /// <summary>One other player's voice: unpacks what arrives, keeps a small reserve so that an uneven connection isn't heard, and
    /// plays it a little louder in the ear that points to them. A lost packet is covered, silence in between is used to catch up.</summary>
    public class VoiceOut : MonoBehaviour
    {
        const int Rate = VoiceCodec.Rate, Size = Rate * 2, Packet = VoiceCodec.PacketLen;
        /// <summary>The reserve in samples: as much as the frame rate needs (packets are sent and read once per frame: 55 ms at 144 fps,
        /// 77 ms at 60 fps), more when the connection stutters.</summary>
        static int Least => (int)(Rate * (0.04f + 2.2f * VoiceChat.Frame));
        const int Most = 10560;

        AudioSource src;
        static AudioClip flat;
        readonly VoiceCodec.Decoder dec = new VoiceCodec.Decoder();
        readonly float[] ring = new float[Size], part = new float[Packet];
        readonly object gate = new object();
        // (shared with the sound thread, only touched inside the lock)
        long wrote, read;
        bool running, ended = true;
        int reserve = 3700;
        bool stuttered;
        Resampler toOut;
        float env, leftNow, leftTo, rightNow, rightTo;
        double ratio = 1;

        ushort next;
        float lastT = -9f;

        /// <summary>How loud they are right now (0..1).</summary>
        public float Level { get; private set; }
        /// <summary>Not a live line: play every sample as it is instead of catching up in pauses (the microphone test).</summary>
        public bool recorded;
        /// <summary>Something is still to be heard.</summary>
        public bool Active { get; private set; }
        public bool Talking => Active && !ended && Time.unscaledTime - lastT < 0.35f;
        /// <summary>Seconds of sound that wait to be played.</summary>
        public float Waiting { get { lock (gate) return (wrote - read) / (float)Rate; } }

        // for tests: packets that came, that were lost and covered, times the reserve ran dry, and what went to the speakers
        public int Came, Lost, Dry;
        public float PeakL, PeakR;
        public float[] Tape;
        public int TapeN;

        public static VoiceOut Create(Transform under)
        {
            var g = new GameObject("VoiceOut");
            g.transform.SetParent(under, false);
            // (the source plays nothing itself: OnAudioFilterRead puts the voice in, both ears worked out here. Unity's own placing
            // of a sound halves the loudness of one that has no place)
            if (flat == null) flat = AudioClip.Create("Nothing", 4096, 1, Rate, false);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.clip = flat;
            s.loop = true;
            s.priority = 0;
            s.spatialBlend = 0;
            var o = g.AddComponent<VoiceOut>();
            o.src = s;
            o.Tune();
            AudioSettings.OnAudioConfigurationChanged += o.Changed;
            return o;
        }

        void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= Changed;

        /// <summary>Another headset was plugged in.</summary>
        void Changed(bool device)
        {
            Tune();
            if (Active && src != null) src.Play();
        }

        void Tune()
        {
            int o = AudioSettings.outputSampleRate;
            lock (gate)
            {
                ratio = Rate / (double)o;
                toOut = new Resampler(Rate, o);
            }
        }

        /// <summary>How loud, and from which side: -1 left, 0 the middle, 1 right (the far ear always gets a good part of it).</summary>
        public void Place(float side, float vol)
        {
            vol *= AudioListener.volume;
            leftTo = vol * (1f - 0.6f * Mathf.Max(0f, side));
            rightTo = vol * (1f + 0.6f * Mathf.Min(0f, side));
        }

        public void Silence()
        {
            if (!Active) return;
            lock (gate)
            {
                read = wrote;
                ended = true;
                running = false;
            }
            Active = false;
            Level = 0;
            src.Stop();
        }

        // ================================================================== a packet arrives
        public void Receive(byte[] d)
        {
            if (!VoiceCodec.Decoder.Header(d, out ushort seq, out bool first, out bool last)) return;
            int gap = (short)(seq - next);
            bool fresh = first || !Active || Mathf.Abs(gap) > 12;
            if (!fresh && gap < 0) return; // (too late, its place is already filled)
            Came++;
            lastT = Time.unscaledTime;
            if (fresh)
            {
                dec.Reset();
                int least = Least;
                lock (gate)
                {
                    // what is still waiting from the sentence before is played to its end
                    if (!running) read = wrote;
                    else for (long pad = reserve - (wrote - read); pad > 0; pad--) ring[wrote++ % Size] = 0f;
                    ended = false;
                    // (a sentence without a gap: a little less will do)
                    if (!stuttered) reserve -= 240;
                    reserve = Math.Max(reserve, least);
                    stuttered = false;
                }
                if (!Active || !src.isPlaying) src.Play();
                Active = true;
            }
            else
                for (; gap > 0; gap--)
                {
                    Lost++;
                    dec.Conceal(part);
                    Write(part, 0);
                }
            next = (ushort)(seq + 1);
            dec.Unpack(d, part);
            // (the very first block leans on one that was never sent: leave it out)
            int from = fresh ? VoiceCodec.Block : 0;
            float sum = 0, top = 0;
            for (int i = from; i < Packet; i++)
            {
                sum += part[i] * part[i];
                top = Mathf.Max(top, Mathf.Abs(part[i]));
            }
            // (no voice is that loud, the sender's limiter sees to it: a broken packet, better a moment of silence than a bang)
            if (top > 2f)
            {
                Array.Clear(part, 0, Packet);
                dec.Reset();
                sum = 0;
            }
            Level = Mathf.Sqrt(sum / Packet);
            // too much in reserve (after a hiccup): a silent moment is the place to catch up
            if (!recorded && top < 0.003f && !fresh && !last && Waiting * Rate > reserve + Packet * 2) return;
            Write(part, from);
            if (last) lock (gate) ended = true;
        }

        void Write(float[] x, int from)
        {
            lock (gate)
            {
                if (wrote - read > Size - Packet * 2) read = wrote - reserve;
                for (int i = from; i < Packet; i++) ring[wrote++ % Size] = x[i];
            }
        }

        void Update()
        {
            if (!Active) return;
            Level = Mathf.MoveTowards(Level, 0, Time.unscaledDeltaTime * 0.6f);
            bool empty;
            lock (gate)
            {
                // the connection broke in the middle of a sentence
                if (!ended && Time.unscaledTime - lastT > 1f) ended = true;
                empty = ended && wrote - read <= 0;
            }
            if (!empty || Time.unscaledTime - lastT < 0.3f) return;
            Active = false;
            Level = 0;
            src.Stop();
        }

        // ================================================================== the sound thread
        void OnAudioFilterRead(float[] data, int channels)
        {
            int n = data.Length / channels;
            lock (gate)
            {
                for (int i = 0; i < n; i++)
                {
                    float v = Next(), l = Bend(v * leftNow), r = Bend(v * rightNow);
                    leftNow += (leftTo - leftNow) * 0.002f;
                    rightNow += (rightTo - rightNow) * 0.002f;
                    int at = i * channels;
                    for (int c = 0; c < channels; c++) data[at + c] = 0f;
                    if (channels == 1) data[at] = 0.5f * (l + r);
                    else (data[at], data[at + 1]) = (l, r);
                    PeakL = Math.Max(PeakL, Math.Abs(l));
                    PeakR = Math.Max(PeakR, Math.Abs(r));
                    if (Tape != null && TapeN < Tape.Length) Tape[TapeN++] = v;
                }
            }
        }

        /// <summary>Louder than full scale (somebody turned all the way up): bent, not cut off.</summary>
        static float Bend(float v)
        {
            float a = Math.Abs(v);
            return a <= 0.8f ? v : Math.Sign(v) * (0.8f + 0.2f * (float)Math.Tanh((a - 0.8f) / 0.2f));
        }

        float Next()
        {
            long left = wrote - read;
            if (!running)
            {
                if (left < reserve && !(ended && left > 0)) return 0f;
                running = true;
                env = 0f;
            }
            float y;
            // (a hair faster while there is too much in reserve: far less than anybody can hear)
            double r = !recorded && left > reserve + Packet * 2 ? ratio * 1.004 : ratio;
            while (!toOut.Pull(r, out y))
            {
                if (read >= wrote)
                {
                    if (ended)
                    {
                        // the end: silence pushes the last samples through
                        running = false;
                        toOut.Clear();
                        return 0f;
                    }
                    Dry++;
                    stuttered = true;
                    running = false;
                    reserve = Math.Min(Most, reserve + 960);
                    toOut.Clear();
                    return 0f;
                }
                toOut.Push(ring[read++ % Size]);
            }
            // running dry in the middle of a word: fade the last 5 ms instead of breaking off
            float to = ended || left > 240 ? 1f : 0f;
            env += Math.Max(-0.005f, Math.Min(0.005f, to - env));
            return y * env;
        }
    }
}

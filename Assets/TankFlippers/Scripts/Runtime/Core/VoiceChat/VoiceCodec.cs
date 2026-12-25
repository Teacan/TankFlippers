using System;

namespace TF
{
    /// <summary>Packs speech for the trip to the other players: 48 kHz, everything up to 16 kHz, about 80 kbit/s while somebody talks.
    /// Works like a music codec: 10.7 ms blocks are split into 341 tones (MDCT), sorted into 23 bands, and every band is rounded just
    /// so finely that the error stays far below the sound in the same band, where nobody can hear it. Each packet can be read on its
    /// own, so a lost one is a short dip and nothing after it breaks. No Unity in here.</summary>
    public static class VoiceCodec
    {
        public const int Rate = 48000, Block = 512, Blocks = 2, PacketLen = Block * Blocks;
        const int Tones = 341, Bands = 23, Loudest = 31;
        static readonly int[] Edge =
        {
            0, 4, 8, 12, 16, 20, 24, 28, 32, 38, 44, 52, 60, 70, 82, 96, 112, 130, 152, 178, 208, 244, 286, Tones
        };
        /// <summary>How far the rounding error stays below the sound, in steps of 3 dB, per band.</summary>
        static readonly int[] Fine = { 8, 8, 9, 10, 10, 10, 10, 10, 10, 10, 10, 10, 9, 8, 7, 6, 6, 6, 5, 5, 5, 5, 5 };
        /// <summary>A band's loudness is a whole number: 3 dB per step, 0 = nothing there.</summary>
        const float Quietest = -96f;
        /// <summary>The error need not be finer than this (3 dB steps above Quietest: far below what a headphone plays).</summary>
        const int Floor = 3;

        static readonly float[] window = new float[Block * 2], preR = new float[Block * 2], preI = new float[Block * 2],
            postR = new float[Block * 2], postI = new float[Block * 2], turnR = new float[Block], turnI = new float[Block],
            backR = new float[Block], backI = new float[Block];
        static readonly float[] stepOf = new float[Loudest + 2];

        static VoiceCodec()
        {
            double m = Block, n0 = 0.5 + m / 2;
            for (int n = 0; n < Block * 2; n++)
            {
                window[n] = (float)Math.Sin(Math.PI * (n + 0.5) / (2 * m));
                preR[n] = (float)Math.Cos(Math.PI * n / (2 * m));
                preI[n] = (float)-Math.Sin(Math.PI * n / (2 * m));
                postR[n] = (float)Math.Cos(Math.PI * (n + n0) / (2 * m));
                postI[n] = (float)Math.Sin(Math.PI * (n + n0) / (2 * m));
            }
            for (int k = 0; k < Block; k++)
            {
                turnR[k] = (float)Math.Cos(Math.PI * n0 * (k + 0.5) / m);
                turnI[k] = (float)Math.Sin(Math.PI * n0 * (k + 0.5) / m);
                backR[k] = (float)Math.Cos(Math.PI * n0 * k / m);
                backI[k] = (float)Math.Sin(Math.PI * n0 * k / m);
            }
            for (int i = 0; i < stepOf.Length; i++) stepOf[i] = (float)(Math.Sqrt(12) * Math.Pow(10, (Quietest + 3 * i) / 20));
        }

        // ------------------------------------------------------------------ sound to tones and back
        sealed class Tone
        {
            readonly Fft fft = new Fft(Block * 2);
            readonly float[] re = new float[Block * 2], im = new float[Block * 2];

            /// <summary>1024 samples to 512 tones.</summary>
            public void Split(float[] x, float[] tones)
            {
                for (int n = 0; n < Block * 2; n++)
                {
                    float v = x[n] * window[n];
                    re[n] = v * preR[n];
                    im[n] = v * preI[n];
                }
                fft.Run(re, im, false);
                float s = (float)Math.Sqrt(2.0 / Block);
                for (int k = 0; k < Block; k++) tones[k] = s * (re[k] * turnR[k] + im[k] * turnI[k]);
            }

            /// <summary>512 tones to 1024 windowed samples (two neighbours laid over each other give the sound back).</summary>
            public void Join(float[] tones, float[] y)
            {
                for (int k = 0; k < Block; k++)
                {
                    re[k] = tones[k] * backR[k];
                    im[k] = tones[k] * backI[k];
                }
                Array.Clear(re, Block, Block);
                Array.Clear(im, Block, Block);
                fft.Run(re, im, true);
                float s = (float)Math.Sqrt(2.0 / Block);
                for (int n = 0; n < Block * 2; n++) y[n] = s * window[n] * (re[n] * postR[n] - im[n] * postI[n]);
            }
        }

        static int StepIndex(int band, int loud) => Math.Max(Floor, loud - Fine[band]);

        /// <summary>The sending side: feed it 1024 samples after the other.</summary>
        public sealed class Encoder
        {
            readonly Tone tone = new Tone();
            readonly float[] past = new float[Block * 2], tones = new float[Block];
            readonly int[] loud = new int[Bands], before = new int[Bands];
            readonly RangeWriter w = new RangeWriter();

            /// <summary>What was heard right before the first packet (every block leans on the one before it).</summary>
            public void Prime(float[] x, int at) => Array.Copy(x, at, past, Block, Block);

            /// <summary>One packet: 3 bytes of header, then the sound. `first` / `last` = where a sentence starts and ends.</summary>
            public byte[] Pack(float[] x, int at, ushort seq, bool first, bool last)
            {
                w.Start();
                for (int b = 0; b < Blocks; b++)
                {
                    Array.Copy(past, Block, past, 0, Block);
                    Array.Copy(x, at + b * Block, past, Block, Block);
                    tone.Split(past, tones);
                    Write(b > 0);
                }
                return w.Finish(3, (byte)((first ? 1 : 0) | (last ? 2 : 0)), (byte)seq, (byte)(seq >> 8));
            }

            void Write(bool again)
            {
                for (int b = 0; b < Bands; b++)
                {
                    double e = 0;
                    for (int k = Edge[b]; k < Edge[b + 1]; k++) e += tones[k] * tones[k];
                    double db = 10 * Math.Log10(e / (Edge[b + 1] - Edge[b]) + 1e-12);
                    int l = (int)Math.Round((db - Quietest) / 3);
                    loud[b] = l <= Floor ? 0 : Math.Min(Loudest, l);
                }
                WriteLoud(again);
                for (int b = 0; b < Bands; b++)
                {
                    int l = loud[b];
                    before[b] = l;
                    if (l == 0) continue;
                    int si = StepIndex(b, l), fine = Math.Min(l - si, VoiceTables.Kinds - 1);
                    float inv = 1f / stepOf[si];
                    int p1 = 0, p2 = 0;
                    for (int k = Edge[b]; k < Edge[b + 1]; k++)
                    {
                        float v = tones[k] * inv, a = Math.Abs(v);
                        // (rounding down a little early costs nothing you can hear and saves bits)
                        int q = (int)(a + 0.44f);
                        Magnitude(q, VoiceTables.Mag[fine][VoiceTables.Ctx(p1, p2)]);
                        if (q > 0) w.Bits(v < 0 ? 1u : 0u, 1);
                        p2 = p1;
                        p1 = q;
                    }
                }
            }

            void Magnitude(int q, int[] cdf)
            {
                int s = Math.Min(q, VoiceTables.Escape);
#if VOICE_TRAIN
                VoiceTables.Count?.Invoke(cdf, s);
#endif
                w.Put(cdf[s], cdf[s + 1]);
                if (s < VoiceTables.Escape) return;
                // the rare loud ones: how many bits, then the bits
                int rest = q - VoiceTables.Escape + 1, bits = 0;
                while (rest >> bits > 1) bits++;
                bits = Math.Min(bits, 15);
                w.Bits((uint)bits, 4);
                w.Bits((uint)(rest & (1 << bits) - 1), bits);
            }

            void WriteLoud(bool again)
            {
                int last = 16;
                for (int b = 0; b < Bands; b++)
                {
                    // guessed from the band before (and from the block before): only the difference is sent
                    int guess = Guess(again, b, last, before);
                    int d = loud[b] - guess, s = Math.Max(-VoiceTables.Jump, Math.Min(VoiceTables.Jump, d));
                    var cdf = VoiceTables.Loud[again ? 1 : 0];
#if VOICE_TRAIN
                    VoiceTables.Count?.Invoke(cdf, s + VoiceTables.Jump);
#endif
                    w.Put(cdf[s + VoiceTables.Jump], cdf[s + VoiceTables.Jump + 1]);
                    if (Math.Abs(s) == VoiceTables.Jump) w.Bits((uint)loud[b], 5);
                    last = loud[b];
                }
            }
        }

        static int Guess(bool again, int b, int last, int[] before) =>
            !again ? last : b == 0 ? before[0] : (before[b] * 3 + (before[b] + last - before[b - 1]) + 2) / 4;

        /// <summary>The receiving side. A packet that never came: `Conceal`.</summary>
        public sealed class Decoder
        {
            readonly Tone tone = new Tone();
            readonly float[] y = new float[Block * 2], tail = new float[Block], tones = new float[Block], kept = new float[Block];
            readonly int[] loud = new int[Bands], before = new int[Bands];
            readonly RangeReader r = new RangeReader();
            readonly Random rng = new Random(5);
            float fade = 1;

            public void Reset()
            {
                Array.Clear(tail, 0, Block);
                Array.Clear(kept, 0, Block);
                fade = 1;
            }

            public static bool Header(byte[] d, out ushort seq, out bool first, out bool last)
            {
                seq = 0;
                first = last = false;
                if (d == null || d.Length < 4 || d.Length > 1200) return false;
                first = (d[0] & 1) != 0;
                last = (d[0] & 2) != 0;
                seq = (ushort)(d[1] | d[2] << 8);
                return true;
            }

            public void Unpack(byte[] d, float[] o)
            {
                r.Start(d, 3);
                for (int b = 0; b < Blocks; b++)
                {
                    Read(b > 0);
                    Out(o, b * Block);
                }
                Array.Copy(tones, kept, Block);
                fade = 1;
            }

            /// <summary>Fills the gap of a lost packet: the last tones go on for a moment, quieter and quieter.</summary>
            public void Conceal(float[] o)
            {
                for (int b = 0; b < Blocks; b++)
                {
                    fade *= 0.62f;
                    for (int k = 0; k < Block; k++) tones[k] = kept[k] * fade * (rng.Next(2) == 0 ? 1 : -1);
                    Out(o, b * Block);
                }
            }

            void Out(float[] o, int at)
            {
                tone.Join(tones, y);
                for (int i = 0; i < Block; i++)
                {
                    o[at + i] = tail[i] + y[i];
                    tail[i] = y[Block + i];
                }
            }

            void Read(bool again)
            {
                Array.Clear(tones, 0, Block);
                int last = 16;
                for (int b = 0; b < Bands; b++)
                {
                    int guess = Guess(again, b, last, before), s = r.Get(VoiceTables.Loud[again ? 1 : 0]) - VoiceTables.Jump;
                    loud[b] = Math.Abs(s) == VoiceTables.Jump ? (int)r.Bits(5) : Math.Max(0, Math.Min(Loudest, guess + s));
                    last = loud[b];
                }
                for (int b = 0; b < Bands; b++)
                {
                    int l = loud[b];
                    before[b] = l;
                    if (l == 0) continue;
                    int si = StepIndex(b, l), fine = Math.Max(0, Math.Min(l - si, VoiceTables.Kinds - 1));
                    float step = stepOf[si];
                    int p1 = 0, p2 = 0;
                    for (int k = Edge[b]; k < Edge[b + 1]; k++)
                    {
                        int q = r.Get(VoiceTables.Mag[fine][VoiceTables.Ctx(p1, p2)]);
                        if (q == VoiceTables.Escape)
                        {
                            int bits = (int)r.Bits(4);
                            q += (1 << bits | (int)r.Bits(bits)) - 1;
                        }
                        if (q > 0) tones[k] = (r.Bits(1) != 0 ? -q : q) * step;
                        p2 = p1;
                        p1 = q;
                    }
                }
            }
        }
    }

    /// <summary>Writes numbers so that likely ones take less than a bit (range coder, 12 bit odds).</summary>
    public sealed class RangeWriter
    {
        ulong low;
        uint range;
        byte cache;
        int cacheN;
        byte[] buf = new byte[4096];
        int n;

        public void Start()
        {
            low = 0;
            range = uint.MaxValue;
            cache = 0;
            cacheN = 1;
            n = 0;
        }

        public void Put(int from, int to)
        {
            uint r = range >> VoiceTables.OddsBits;
            low += (ulong)r * (uint)from;
            range = r * (uint)(to - from);
            while (range < 1u << 24) { range <<= 8; Shift(); }
        }

        public void Bits(uint v, int count)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                range >>= 1;
                if ((v >> i & 1) != 0) low += range;
                while (range < 1u << 24) { range <<= 8; Shift(); }
            }
        }

        void Shift()
        {
            if ((uint)low < 0xFF000000u || low >> 32 != 0)
            {
                byte carry = (byte)(low >> 32), c = cache;
                do { Add((byte)(c + carry)); c = 0xFF; } while (--cacheN > 0);
                cache = (byte)(low >> 24);
            }
            cacheN++;
            low = (uint)low << 8;
        }

        void Add(byte b)
        {
            if (n == buf.Length) Array.Resize(ref buf, n * 2);
            buf[n++] = b;
        }

        public byte[] Finish(int head, params byte[] header)
        {
            for (int i = 0; i < 5; i++) Shift();
            // (the first byte is always 0, and zeros at the end need not travel)
            int end = n;
            while (end > 1 && buf[end - 1] == 0) end--;
            var o = new byte[head + end - 1];
            Array.Copy(header, o, head);
            Array.Copy(buf, 1, o, head, end - 1);
            return o;
        }
    }

    public sealed class RangeReader
    {
        uint code, range;
        byte[] d;
        int at;

        public void Start(byte[] data, int from)
        {
            d = data;
            at = from;
            range = uint.MaxValue;
            code = 0;
            for (int i = 0; i < 4; i++) code = code << 8 | Next();
        }

        byte Next() => at < d.Length ? d[at++] : (byte)0;

        /// <summary>Which of the `cdf`'s numbers comes next.</summary>
        public int Get(int[] cdf)
        {
            uint r = range >> VoiceTables.OddsBits;
            int v = (int)Math.Min(code / r, (1u << VoiceTables.OddsBits) - 1), s = 0;
            while (s < cdf.Length - 2 && cdf[s + 1] <= v) s++;
            code -= r * (uint)cdf[s];
            range = r * (uint)(cdf[s + 1] - cdf[s]);
            while (range < 1u << 24) { range <<= 8; code = code << 8 | Next(); }
            return s;
        }

        public uint Bits(int count)
        {
            uint v = 0;
            for (int i = 0; i < count; i++)
            {
                range >>= 1;
                uint bit = code >= range ? 1u : 0u;
                if (bit != 0) code -= range;
                v = v << 1 | bit;
                while (range < 1u << 24) { range <<= 8; code = code << 8 | Next(); }
            }
            return v;
        }
    }
}

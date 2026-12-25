using System;

namespace TF
{
    /// <summary>Cleans what the microphone hears before anybody else does: takes away rumble, learns the room's own noise (fan, hiss,
    /// hum) from the quiet moments and subtracts it tone by tone, brings every voice to the same loudness and catches peaks before
    /// they crackle. Nothing in here colours the voice. No Unity in here.</summary>
    public sealed class VoiceClean
    {
        public const int Block = 512, Rate = 48000;
        const int Size = Block * 2, Bins = Block + 1;
        /// <summary>What is left of the room's noise while somebody talks (-18 dB: soft and even, a deeper cut starts to warble).</summary>
        const float Left = 0.126f;
        /// <summary>How loud everybody ends up, and the ceiling (dB of full scale).</summary>
        const float Target = -20f;
        const float Ceiling = 0.88f;

        /// <summary>Settings: noise suppression, even volume, the player's own microphone volume (1 = as it comes).</summary>
        public bool cutNoise = true, evenOut = true;
        public float gain = 1f;
        /// <summary>The last block: loudness in dB (cleaned, before the volume is evened out), and is somebody speaking?</summary>
        public float Loud { get; private set; } = -90f;
        public bool Speech { get; private set; }
        /// <summary>By how many dB the voice is turned up right now.</summary>
        public float Lift { get; private set; }

        readonly Fft fft = new Fft(Size);
        readonly float[] win = new float[Size], past = new float[Size], re = new float[Size], im = new float[Size], tail = new float[Block];
        readonly float[] power = new float[Bins], smooth = new float[Bins], low = new float[Bins], lowNext = new float[Bins],
            noise = new float[Bins], busy = new float[Bins], clean = new float[Bins], cut = new float[Bins];
        Biquad rumble = Biquad.HighPass(75, Rate), rumble2 = Biquad.HighPass(75, Rate);
        int age, sinceLow, spoken;
        float hush = 1f, quietFor;
        // the limiter looks 5 ms ahead
        const int Step = 64, Ahead = 4;
        readonly float[] wait = new float[Block + Step * Ahead];
        readonly float[] peak = new float[Block / Step + Ahead];
        float lastGain = 1f, limit = 1f;

        public VoiceClean()
        {
            for (int i = 0; i < Size; i++) win[i] = (float)Math.Sin(Math.PI * (i + 0.5) / Size);
        }

        /// <summary>512 samples in, 512 cleaned samples out (they come about 16 ms later).</summary>
        public void Run(float[] x)
        {
            Array.Copy(past, Block, past, 0, Block);
            for (int i = 0; i < Block; i++) past[Block + i] = rumble2.Run(rumble.Run(x[i]));
            for (int i = 0; i < Size; i++)
            {
                re[i] = past[i] * win[i];
                im[i] = 0;
            }
            fft.Run(re, im, false);
            for (int k = 0; k < Bins; k++) power[k] = re[k] * re[k] + im[k] * im[k] + 1e-9f;
            LearnNoise();
            bool voice = FindCuts();
            // while nobody speaks the rest of the noise goes down as well, slowly and without a click
            quietFor = voice ? 0 : quietFor + Block / (float)Rate;
            float to = cutNoise && quietFor > 0.22f ? 0.2f : 1f, was = hush;
            hush += (to - hush) * (to > hush ? 0.7f : 0.09f);
            double e = 0;
            for (int k = 0; k < Bins; k++)
            {
                float g = cutNoise ? cut[k] : 1f;
                re[k] *= g;
                im[k] *= g;
                if (k > 0 && k < Block)
                {
                    re[Size - k] = re[k];
                    im[Size - k] = -im[k];
                }
                if (k >= 3 && k < 171) e += re[k] * re[k] + im[k] * im[k];
            }
            Loud = (float)(10 * Math.Log10(2 * e / (Size * (double)Block) + 1e-9)) + 20f * (float)Math.Log10(Math.Max(gain, 0.001f));
            Speech = quietFor < 0.12f;
            fft.Run(re, im, true);
            for (int i = 0; i < Block; i++)
            {
                float y = tail[i] + re[i] * win[i] / Size;
                tail[i] = re[Block + i] * win[Block + i] / Size;
                x[i] = y * (was + (hush - was) * i / Block);
            }
            Level(x);
        }

        /// <summary>The room's noise per tone: what stays when the quietest moment of the last second is followed.</summary>
        void LearnNoise()
        {
            bool turn = ++sinceLow >= 75;
            if (turn) sinceLow = 0;
            age++;
            for (int k = 0; k < Bins; k++)
            {
                float p = power[k], near = 0.25f * power[Math.Max(0, k - 1)] + 0.5f * p + 0.25f * power[Math.Min(Bins - 1, k + 1)];
                if (age <= 24)
                {
                    // the first quarter of a second: simply the average
                    noise[k] += (p - noise[k]) / age;
                    smooth[k] = low[k] = lowNext[k] = Math.Max(1e-9f, noise[k]);
                    continue;
                }
                smooth[k] += (near - smooth[k]) * 0.3f;
                low[k] = Math.Min(low[k], smooth[k]);
                lowNext[k] = Math.Min(lowNext[k], smooth[k]);
                if (turn)
                {
                    low[k] = Math.Min(lowNext[k], smooth[k]);
                    lowNext[k] = smooth[k];
                }
                // (the first moment of a word must not count as noise: a tone that suddenly stands out is left alone at once)
                bool stands = smooth[k] > low[k] * 4f || near > low[k] * 12f;
                busy[k] = stands ? 1f : busy[k] * 0.8f;
                float keep = 0.92f + 0.08f * busy[k];
                noise[k] = Math.Max(1e-9f, noise[k] * keep + Math.Min(p, noise[k] * 6f) * (1f - keep));
            }
        }

        /// <summary>How much of each tone is voice (Ephraim and Malah's log spectral amplitude, which leaves no chirping behind). True =
        /// somebody speaks: a good part of the sound between 200 and 4000 Hz is not noise.</summary>
        bool FindCuts()
        {
            float all = 0, kept = 0;
            // (noise that nobody would hear anyway is no reason to touch the voice: a quiet room passes unchanged)
            float unheard = 8e-6f / (float)Math.Pow(10, Lift / 10);
            for (int k = 0; k < Bins; k++)
            {
                float over = Math.Min(power[k] / noise[k], 1000f);
                float prior = Math.Max(0.97f * clean[k] / noise[k] + 0.03f * Math.Max(over - 1f, 0f), 0.004f);
                float share = prior / (1f + prior), v = Math.Max(share * over, 1e-4f);
                float g = share * (float)Math.Exp(0.5 * E1(v));
                g = Math.Min(1f, Math.Max(g, Math.Max(Left, (float)Math.Sqrt(unheard / noise[k]))));
                cut[k] = g;
                clean[k] = g * g * power[k];
                if (k < 4 || k > 85) continue;
                all += power[k];
                kept += clean[k];
            }
            return kept > all * 0.35f && all > 1e-4f;
        }

        /// <summary>The exponential integral, near enough.</summary>
        static double E1(double v)
        {
            if (v > 1)
            {
                double a = v * v + 2.334733 * v + 0.250621, b = v * v + 3.330657 * v + 1.681534;
                return Math.Exp(-v) / v * a / b;
            }
            return -Math.Log(v) - 0.57721566 + v * (0.99999193 + v * (-0.24991055 + v * (0.05519968 + v * (-0.00976004 + v * 0.00107857))));
        }

        /// <summary>Even volume, then the limiter.</summary>
        void Level(float[] x)
        {
            if (!evenOut) Lift = 0;
            else if (Speech && Loud > -58f)
            {
                float want = Math.Max(-12f, Math.Min(24f, Target - Loud)), way = want - Lift;
                // (down quickly, up gently: a shout is tamed at once, a pause pumps nothing up)
                // (the very first words: much quicker, or somebody with a quiet microphone starts out whispering)
                float hurry = spoken < 60 ? 5f : 1f;
                spoken++;
                Lift += Math.Max(-0.35f * hurry, Math.Min(0.09f * hurry, way * 0.04f * hurry));
            }
            float now = gain * (float)Math.Pow(10, Lift / 20);
            Array.Copy(wait, Block, wait, 0, Step * Ahead);
            Array.Copy(peak, Block / Step, peak, 0, Ahead);
            for (int s = 0; s < Block / Step; s++)
            {
                float top = 0;
                for (int i = 0; i < Step; i++)
                {
                    int j = s * Step + i;
                    float v = x[j] * (lastGain + (now - lastGain) * j / Block);
                    wait[Step * Ahead + j] = v;
                    top = Math.Max(top, Math.Abs(v));
                }
                peak[Ahead + s] = top;
            }
            lastGain = now;
            for (int s = 0; s < Block / Step; s++)
            {
                float want = 1f;
                for (int a = 0; a <= Ahead; a++) if (peak[s + a] > Ceiling) want = Math.Min(want, Ceiling / peak[s + a]);
                // (the way down is finished when the peak arrives, the way up takes a tenth of a second)
                float from = limit, need = want;
                for (int a = 1; a <= Ahead; a++)
                    if (peak[s + a] > Ceiling) need = Math.Min(need, from + (Ceiling / peak[s + a] - from) / a);
                limit = Math.Min(peak[s] > Ceiling ? Ceiling / peak[s] : 1f, need < from ? need : from + (want - from) * 0.013f);
                for (int i = 0; i < Step; i++)
                {
                    float v = wait[s * Step + i] * (from + (limit - from) * i / Step);
                    x[s * Step + i] = Math.Max(-0.98f, Math.Min(0.98f, v));
                }
            }
        }
    }
}

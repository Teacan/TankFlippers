using System;

namespace TF
{
    /// <summary>The voice chat's arithmetic, without Unity: Fourier transform, a clean change of sample rate, a filter.</summary>
    public sealed class Fft
    {
        readonly int n;
        readonly int[] rev;
        readonly float[] co, si;

        public Fft(int size)
        {
            n = size;
            rev = new int[n];
            co = new float[n / 2];
            si = new float[n / 2];
            int bits = 0;
            while (1 << bits < n) bits++;
            for (int i = 0; i < n; i++)
            {
                int r = 0;
                for (int b = 0; b < bits; b++) if ((i & 1 << b) != 0) r |= 1 << (bits - 1 - b);
                rev[i] = r;
            }
            for (int i = 0; i < n / 2; i++)
            {
                co[i] = (float)Math.Cos(2 * Math.PI * i / n);
                si[i] = (float)Math.Sin(2 * Math.PI * i / n);
            }
        }

        /// <summary>In place; `back` = the inverse without the division by the size.</summary>
        public void Run(float[] re, float[] im, bool back)
        {
            for (int i = 0; i < n; i++)
            {
                int j = rev[i];
                if (j <= i) continue;
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                int half = len >> 1, step = n / len;
                for (int a = 0; a < n; a += len)
                    for (int k = 0; k < half; k++)
                    {
                        float c = co[k * step], s = back ? si[k * step] : -si[k * step];
                        int p = a + k, q = p + half;
                        float xr = re[q] * c - im[q] * s, xi = re[q] * s + im[q] * c;
                        re[q] = re[p] - xr;
                        im[q] = im[p] - xi;
                        re[p] += xr;
                        im[p] += xi;
                    }
            }
        }
    }

    /// <summary>Turns one sample rate into another with a long smooth filter (nothing folds back, nothing rings). Push samples in,
    /// pull them out one by one; `ratio` = input samples per output sample and may drift a little.</summary>
    public sealed class Resampler
    {
        const int Phases = 256;
        readonly int taps;
        readonly float[] table;
        readonly float[] ring;
        readonly int mask;
        long written;
        double pos;

        public Resampler(double from, double to, int width = 24)
        {
            double cut = Math.Min(1.0, to / from) * 0.94;
            taps = (int)Math.Ceiling(width / Math.Min(1.0, to / from) / 2) * 2;
            table = new float[(Phases + 1) * taps];
            for (int p = 0; p <= Phases; p++)
            {
                double sum = 0, f = p / (double)Phases;
                for (int i = 0; i < taps; i++)
                {
                    double x = i - taps / 2 + 1 - f, y = x / (taps / 2);
                    double w = Math.Abs(y) >= 1 ? 0 : 0.42 + 0.5 * Math.Cos(Math.PI * y) + 0.08 * Math.Cos(2 * Math.PI * y);
                    double v = (Math.Abs(x) < 1e-9 ? cut : Math.Sin(Math.PI * cut * x) / (Math.PI * x)) * w;
                    table[p * taps + i] = (float)v;
                    sum += v;
                }
                for (int i = 0; i < taps; i++) table[p * taps + i] /= (float)sum;
            }
            int size = 1;
            while (size < taps * 4 + 4096) size <<= 1;
            ring = new float[size];
            mask = size - 1;
            Clear();
        }

        public void Clear()
        {
            Array.Clear(ring, 0, ring.Length);
            written = taps;
            pos = taps / 2;
        }

        public void Push(float x) => ring[written++ & mask] = x;

        /// <summary>False = more input is needed first.</summary>
        public bool Pull(double ratio, out float y)
        {
            y = 0;
            long at = (long)pos;
            if (at + taps / 2 >= written) return false;
            double f = (pos - at) * Phases;
            int p = (int)f;
            float k = (float)(f - p);
            int a = p * taps, b = a + taps;
            long from = at - taps / 2 + 1;
            float s0 = 0, s1 = 0;
            for (int i = 0; i < taps; i++)
            {
                float v = ring[from + i & mask];
                s0 += v * table[a + i];
                s1 += v * table[b + i];
            }
            y = s0 + (s1 - s0) * k;
            pos += ratio;
            return true;
        }
    }

    /// <summary>A second order filter (here: takes rumble and pops away below the voice).</summary>
    public struct Biquad
    {
        float b0, b1, b2, a1, a2, z1, z2;

        public static Biquad HighPass(double hz, double rate, double q = 0.7071)
        {
            double w = 2 * Math.PI * hz / rate, c = Math.Cos(w), al = Math.Sin(w) / (2 * q), a0 = 1 + al;
            return new Biquad
            {
                b0 = (float)((1 + c) / 2 / a0), b1 = (float)(-(1 + c) / a0), b2 = (float)((1 + c) / 2 / a0),
                a1 = (float)(-2 * c / a0), a2 = (float)((1 - al) / a0),
            };
        }

        public float Run(float x)
        {
            float y = b0 * x + z1;
            z1 = b1 * x - a1 * y + z2 + 1e-20f;
            z2 = b2 * x - a2 * y;
            return y;
        }
    }
}

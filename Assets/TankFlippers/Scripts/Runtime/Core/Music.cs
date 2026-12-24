using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>Where the music comes from: <see cref="Play"/> tells the <see cref="Radio"/> what kind of place this is.
    /// The first soundtrack (synthesized loops, one per kind of place) lives on as the radio's hold music.</summary>
    public static class Music
    {
        /// <summary>0 shop, 1 homes, 2 apartments, 3 restaurant / hotel, 4 facility, 5 park, 6 night jobs, 7 title.</summary>
        public static void Play(int track) => Radio.Area(track);

        static readonly Dictionary<int, AudioClip> cache = new Dictionary<int, AudioClip>();
        const int SR = 32000;

        /// <summary>One of the old loops, composed on first use.</summary>
        public static AudioClip Loop(int track)
        {
            if (!cache.TryGetValue(track, out var clip) || clip == null) { clip = Compose(track); cache[track] = clip; }
            return clip;
        }

        // ------------------------------------------------------------------ composition
        struct Style
        {
            public float bpm;
            public int root;
            public int[] scale;
            public int[][] chords;
            public int swingPct;
            public int lead;
            public float drive;
            public int seed;
            public bool fourOnFloor;
        }

        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }, Minor = { 0, 2, 3, 5, 7, 8, 10 }, Dorian = { 0, 2, 3, 5, 7, 9, 10 },
            Mixo = { 0, 2, 4, 5, 7, 9, 10 };

        static Style StyleFor(int t)
        {
            switch (t)
            {
                case 0:
                    return new Style
                        { bpm = 88, root = 53, scale = Major,
                            chords = new[] { new[] { 0, 4, 7, 11 }, new[] { -1, 2, 7, 11 }, new[] { 2, 5, 9, 12 }, new[] { -5, 2, 5, 11 } },
                            swingPct = 20, lead = 0, drive = 0.5f, seed = 11 };      // shop: lofi
                case 1:
                    return new Style
                        { bpm = 108, root = 48, scale = Major,
                            chords = new[] { new[] { 0, 4, 7, 9 }, new[] { 5, 9, 12, 16 }, new[] { 2, 5, 9, 12 }, new[] { 7, 11, 14, 17 } },
                            swingPct = 12, lead = 1, drive = 0.7f, seed = 23 };      // homes: bouncy
                case 2:
                    return new Style
                        { bpm = 100, root = 50, scale = Dorian,
                            chords = new[] { new[] { 0, 3, 7, 10 }, new[] { 5, 9, 12, 15 }, new[] { 0, 3, 7, 10 },
                                new[] { 7, 10, 14, 17 } }, swingPct = 16, lead = 2, drive = 0.6f, seed = 37 };    // apartments: funky
                case 3:
                    return new Style
                        { bpm = 118, root = 52, scale = Mixo,
                            chords = new[] { new[] { 0, 4, 7, 10 }, new[] { -2, 2, 5, 9 }, new[] { 5, 9, 12, 16 }, new[] { 0, 4, 7, 10 } },
                            swingPct = 0, lead = 1, drive = 0.8f, seed = 41, fourOnFloor = true };   // restaurant/hotel
                case 4:
                    return new Style
                        { bpm = 104, root = 45, scale = Minor,
                            chords = new[] { new[] { 0, 3, 7, 10 }, new[] { -4, 0, 3, 7 }, new[] { -2, 2, 5, 9 }, new[] { -5, -2, 2, 5 } },
                            swingPct = 0, lead = 3, drive = 0.9f, seed = 53, fourOnFloor = true };  // facility: synthy
                case 5:
                    return new Style
                        { bpm = 126, root = 55, scale = Major,
                            chords = new[] { new[] { 0, 4, 7, 12 }, new[] { 5, 9, 12, 17 }, new[] { 7, 11, 14, 19 },
                                // park: carnival
                                new[] { 0, 4, 7, 12 } }, swingPct = 8, lead = 2, drive = 1f, seed = 67, fourOnFloor = true };
                case 6:
                    return new Style
                        { bpm = 84, root = 43, scale = Minor,
                            chords = new[] { new[] { 0, 3, 7, 10 }, new[] { -4, 0, 3, 7 }, new[] { -5, -2, 2, 5 }, new[] { -4, 0, 3, 8 } },
                            swingPct = 30, lead = 2, drive = 0.35f, seed = 67 };  // night jobs: sneaky
                default:
                    return new Style
                        { bpm = 80, root = 50, scale = Major,
                            chords = new[] { new[] { 0, 4, 7, 11, 14 }, new[] { 5, 9, 12, 16 }, new[] { -3, 0, 4, 7 },
                                new[] { 2, 5, 9, 12 } }, swingPct = 22, lead = 0, drive = 0.35f, seed = 5 };   // title: dreamy
            }
        }

        static float Mtof(float m) => 440f * Mathf.Pow(2, (m - 69) / 12f);

        static AudioClip Compose(int track)
        {
            var st = StyleFor(track);
            var rng = new System.Random(st.seed);
            int bars = 8;
            float beat = 60f / st.bpm;
            float step = beat / 4f;
            int steps = bars * 16;
            int len = (int)(steps * step * SR);
            var buf = new float[len];
            var bus = new float[len]; // sidechained (non-drum)

            // --- melody pattern (2 bars repeated with variation)
            int[] mel = new int[32]; // scale degree + 100 = rest
            for (int i = 0; i < 32; i++)
            {
                bool on = (i % 4 == 0 && rng.NextDouble() < 0.75) || (i % 2 == 0 && rng.NextDouble() < 0.35) || rng.NextDouble() < 0.1;
                mel[i] = on ? rng.Next(0, 9) : 100;
            }
            for (int s = 0; s < steps; s++)
            {
                int bar = s / 16, inBar = s % 16;
                float swing = (s % 2 == 1) ? step * st.swingPct / 100f : 0;
                int t0 = (int)((s * step + swing) * SR);
                var ch = st.chords[(bar / 2) % st.chords.Length];
                // drums
                bool kick = st.fourOnFloor ? inBar % 4 == 0 : (inBar == 0 || inBar == 10 || (inBar == 7 && rng.NextDouble() < 0.3));
                bool snare = inBar == 4 || inBar == 12;
                bool hat = inBar % 2 == 0 || (st.drive > 0.7f && rng.NextDouble() < 0.4);
                if (kick) AddKick(buf, t0, 0.9f);
                if (snare) AddSnare(buf, t0, 0.45f * (0.6f + st.drive * 0.4f), rng);
                if (hat) AddHat(buf, t0, (inBar % 4 == 2 ? 0.16f : 0.09f) * (0.5f + st.drive * 0.5f), rng,
                    st.fourOnFloor && inBar % 4 == 2);
                // bass
                if (inBar == 0 || inBar == 6 || inBar == 8 || (inBar == 14 && st.drive > 0.5f) || (inBar == 11 && st.drive > 0.75f))
                {
                    int note = st.root - 12 + ch[0] + (inBar == 14 ? 7 : inBar == 11 ? 12 : 0);
                    AddBass(bus, t0, Mtof(note), step * (inBar == 0 || inBar == 8 ? 5 : 2), 0.42f);
                }
                // chords: keys stabs
                if (inBar == 0 || (inBar == 6 && st.drive > 0.4f) || (inBar == 10 && st.drive > 0.65f))
                {
                    float dur = inBar == 0 ? step * 6 : step * 3;
                    for (int k = 1; k < ch.Length; k++) AddKeys(bus, t0 + k * 40, Mtof(st.root + ch[k]), dur, 0.11f, st.lead == 3);
                }
                // melody
                int mi = (s % 32);
                int deg = mel[mi];
                if (deg != 100 && !(bar % 4 == 3 && inBar >= 8))
                {
                    if (bar >= 4 && mi % 8 == 4) deg += 2; // variation in second half
                    int oct = deg / st.scale.Length;
                    int d = deg % st.scale.Length;
                    int note = st.root + 12 + st.scale[d] + oct * 12;
                    // keep near chord tones on downbeats
                    if (inBar % 4 == 0) note = st.root + 12 + ch[(deg % 3) + 1 < ch.Length ? (deg % 3) + 1 : 1];
                    AddLead(bus, t0, Mtof(note), step * (rng.NextDouble() < 0.4 ? 2 : 1.4f), 0.13f, st.lead);
                }
            }
            // sidechain-ish pump from the kick grid + mix
            float beatS = beat * SR;
            for (int i = 0; i < len; i++)
            {
                float ph = (i % beatS) / beatS;
                float duck = st.fourOnFloor || st.drive > 0.6f ? 0.6f + 0.4f * Mathf.Clamp01(ph * 3.5f) : 1f;
                buf[i] += bus[i] * duck;
            }
            // soft clip + normalize
            float peak = 0.01f;
            for (int i = 0; i < len; i++)
            {
                buf[i] = (float)Math.Tanh(buf[i] * 1.2f);
                peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            }
            for (int i = 0; i < len; i++) buf[i] *= 0.85f / peak;
            var c = AudioClip.Create("music" + track, len, 1, SR, false);
            c.SetData(buf, 0);
            return c;
        }

        static void Put(float[] b, int i, float v) { b[i % b.Length] += v; }

        static void AddKick(float[] b, int t0, float amp)
        {
            int n = (int)(0.32f * SR);
            float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += 2 * Mathf.PI * (45 + 110 * Mathf.Exp(-t * 30)) / SR;
                Put(b, t0 + i, Mathf.Sin(ph) * Mathf.Exp(-t * 9) * amp);
            }
        }

        static void AddSnare(float[] b, int t0, float amp, System.Random r)
        {
            int n = (int)(0.22f * SR);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float nz = (float)r.NextDouble() * 2 - 1;
                lp += (nz - lp) * 0.5f;
                Put(b, t0 + i,
                    ((nz - lp * 0.5f) * Mathf.Exp(-t * 20) + Mathf.Sin(2 * Mathf.PI * 190 * t) * Mathf.Exp(-t * 35) * 0.6f) * amp);
            }
        }

        static void AddHat(float[] b, int t0, float amp, System.Random r, bool open)
        {
            int n = (int)((open ? 0.15f : 0.05f) * SR);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float nz = (float)r.NextDouble() * 2 - 1;
                lp += (nz - lp) * 0.7f;
                Put(b, t0 + i, (nz - lp) * Mathf.Exp(-t * (open ? 22 : 70)) * amp);
            }
        }

        static void AddBass(float[] b, int t0, float f, float dur, float amp)
        {
            int n = (int)((dur + 0.05f) * SR);
            float ph = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += 2 * Mathf.PI * f / SR;
                float v = Mathf.Sin(ph) + 0.35f * Mathf.Sin(ph * 2) + 0.15f * (Mathf.Repeat(ph / (2 * Mathf.PI), 1) * 2 - 1);
                lp += (v - lp) * 0.3f;
                float env = Mathf.Min(1, t * 200) * (t < dur ? 1 - t / dur * 0.35f : Mathf.Max(0, 1 - (t - dur) * 20) * 0.65f);
                Put(b, t0 + i, lp * env * amp);
            }
        }

        static void AddKeys(float[] b, int t0, float f, float dur, float amp, bool synth)
        {
            int n = (int)((dur + 0.4f) * SR);
            float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += 2 * Mathf.PI * f / SR;
                float v = synth ? (Mathf.Repeat(ph / (2 * Mathf.PI), 1) * 2 - 1) * 0.5f + Mathf.Sin(ph * 1.005f) * 0.5f
                    : Mathf.Sin(ph) + 0.4f * Mathf.Sin(ph * 2) * Mathf.Exp(-t * 6)
                        + 0.2f * Mathf.Sin(ph * 3) * Mathf.Exp(-t * 10);
                float env = Mathf.Min(1, t * 120) * Mathf.Exp(-t * (synth ? 1.2f : 2.2f)) * (t < dur ? 1 : Mathf.Max(0, 1 - (t - dur) * 3));
                float trem = 1 + 0.12f * Mathf.Sin(t * 2 * Mathf.PI * 4.5f);
                Put(b, t0 + i, v * env * trem * amp);
            }
        }

        static void AddLead(float[] b, int t0, float f, float dur, float amp, int kind)
        {
            int n = (int)((dur + 0.3f) * SR);
            float ph = 0, lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float vib = 1 + (t > 0.12f ? 0.006f * Mathf.Sin(t * 2 * Mathf.PI * 5.5f) : 0);
                ph += 2 * Mathf.PI * f * vib / SR;
                float v;
                switch (kind)
                {
                    case 0: v = Mathf.Sin(ph) + 0.25f * Mathf.Sin(ph * 3) * Mathf.Exp(-t * 8); break;                          // soft vibes
                    // marimba-ish fm
                    case 1: v = Mathf.Sin(ph + 1.8f * Mathf.Sin(ph * 2) * Mathf.Exp(-t * 6)); break;
                    // square
                    case 2:
                        v = (Mathf.Repeat(ph / (2 * Mathf.PI), 1) < 0.5f ? 1 : -1) * 0.5f;
                        lp += (v - lp) * 0.25f;
                        v = lp;
                        break;
                    // saw pluck
                    default:
                        v = (Mathf.Repeat(ph / (2 * Mathf.PI), 1) * 2 - 1) * 0.6f;
                        lp += (v - lp) * (0.08f + 0.3f * Mathf.Exp(-t * 10));
                        v = lp * 1.4f;
                        break;
                }
                float env = Mathf.Min(1, t * 300) * (kind == 1 ? Mathf.Exp(-t * 7)
                    : Mathf.Exp(-t * 3)) * (t < dur ? 1 : Mathf.Max(0, 1 - (t - dur) * 8));
                Put(b, t0 + i, v * env * amp);
            }
        }
    }
}

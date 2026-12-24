using System;
using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    public enum SfxId
    {
        Click, Hover, Bonk, Bubble, Coin, Ding, Equip, HighFive, Jump, Pick, Place, Pocket, Pop, Sad, Screw, Unscrew,
        Whoosh, Splash, Sparkle, Slap, Thud, Step, Talk, Error, LevelUp, Notify, Open, Close, Catch, Cash,
        Squish, Clack, Tug, Reel, Gravel, Pump, Horn, Door, Trumpet, Roar, Chatter, Squeak, Count
    }

    /// <summary>All sound effects are synthesized at startup (no audio assets needed).</summary>
    public static class Sfx
    {
        const int SR = 44100;
        static AudioClip[] clips;
        static AudioClip[] loopClips;
        static AudioSource ui;
        static readonly List<AudioSource> pool = new List<AudioSource>();
        static AudioSource[] loops;
        static GameObject host;
        static readonly float[] lastPlay = new float[(int)SfxId.Count];
        static System.Random rng = new System.Random(7);

        public static void Init()
        {
            if (host != null) return;
            host = new GameObject("Sfx");
            UnityEngine.Object.DontDestroyOnLoad(host);
            ui = host.AddComponent<AudioSource>();
            ui.playOnAwake = false;
            ui.spatialBlend = 0;
            clips = new AudioClip[(int)SfxId.Count];
            for (int i = 0; i < clips.Length; i++) clips[i] = Make((SfxId)i);
            loopClips = new[] { MakeScrub(), MakeHose(), MakeWasher(), MakeVac(), MakeSwish(), MakeEngine(), MakeSiren(), MakeToyMotor(),
                MakeRev() };
            loops = new AudioSource[loopClips.Length];
            for (int i = 0; i < loops.Length; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.clip = loopClips[i];
                s.loop = true;
                s.playOnAwake = false;
                s.volume = 0;
                s.spatialBlend = 0;
                loops[i] = s;
            }
            for (int i = 0; i < 24; i++)
            {
                var g = new GameObject("Sfx3D");
                g.transform.SetParent(host.transform);
                var s = g.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 1;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 1.5f;
                s.maxDistance = 26;
                s.dopplerLevel = 0;
                pool.Add(s);
            }
        }

        static float Vol => Options.MasterVol * Options.SfxVol;

        public static void Play(SfxId id, float vol = 1f, float pitch = 1f)
        {
            if (clips == null) Init();
            int i = (int)id;
            if (Time.unscaledTime - lastPlay[i] < 0.03f) return;
            lastPlay[i] = Time.unscaledTime;
            ui.pitch = pitch * (1f + ((float)rng.NextDouble() - 0.5f) * 0.06f);
            ui.PlayOneShot(clips[i], vol * Vol);
        }

        public static void At(SfxId id, Vector3 pos, float vol = 1f, float pitch = 1f)
        {
            if (clips == null) Init();
            AudioSource best = null;
            foreach (var s in pool) if (!s.isPlaying) { best = s; break; }
            if (best == null) best = pool[rng.Next(pool.Count)];
            best.transform.position = pos;
            best.clip = clips[(int)id];
            best.volume = vol * Vol;
            best.pitch = pitch * (1f + ((float)rng.NextDouble() - 0.5f) * 0.12f);
            best.Play();
        }

        /// <summary>Continuous sounds (0 scrub, 1 hose, 2 washer, 3 vacuum, 4 net swishing through water, 5 jet boat engine, 6 police
        /// siren, 7 a tiny diver's decor vehicle: a buzzy toy motor).</summary>
        public static void Loop(int idx, bool on, float vol, float pitch)
        {
            if (loops == null) Init();
            var s = loops[idx];
            if (s == null) return; // quitting: the audio objects are already gone
            float target = on ? vol * Vol : 0;
            s.volume = Mathf.MoveTowards(s.volume, target, Time.deltaTime * (on ? 6f : 4f));
            s.pitch = Mathf.Lerp(s.pitch, pitch, Time.deltaTime * 8f);
            if (s.volume > 0.001f && !s.isPlaying) s.Play();
            else if (s.volume <= 0.001f && s.isPlaying) s.Stop();
        }

        public static void StopLoops()
        {
            if (loops == null) return;
            foreach (var s in loops) if (s) { s.volume = 0; s.Stop(); }
        }

        // ------------------------------------------------------------------ synthesis
        static float Rnd() => (float)rng.NextDouble() * 2f - 1f;
        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d);

        static AudioClip Clip(string name, float[] d)
        {
            // gentle limiter
            float peak = 0.001f;
            foreach (var v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            float g = peak > 0.95f ? 0.95f / peak : 1f;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
            var c = AudioClip.Create(name, d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        delegate float Gen(float t, int i);

        static float[] Render(float len, Gen g)
        {
            int n = Mathf.Max(1, (int)(len * SR));
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = g(i / (float)SR, i);
            // fade edges
            int f = Mathf.Min(64, n / 4);
            for (int i = 0; i < f; i++) { d[i] *= i / (float)f; d[n - 1 - i] *= i / (float)f; }
            return d;
        }

        static AudioClip Make(SfxId id)
        {
            float ph = 0, lp = 0, lp2 = 0;
            switch (id)
            {
                case SfxId.Click:
                    return Clip("click",
                        Render(0.06f, (t, i) => Mathf.Sin(2 * Mathf.PI * (1400 - t * 9000) * t) * Env(t, 0.001f, 0.012f) * 0.6f));
                case SfxId.Hover:
                    return Clip("hover", Render(0.05f, (t, i) => Mathf.Sin(2 * Mathf.PI * 2200 * t) * Env(t, 0.002f, 0.01f) * 0.25f));
                case SfxId.Bonk:
                    return Clip("bonk", Render(0.35f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (320 * Mathf.Exp(-t * 9) + 90) / SR;
                        return (Mathf.Sin(ph) + 0.3f * Mathf.Sin(ph * 2.7f)) * Env(t, 0.002f, 0.09f) * 0.8f;
                    }));
                case SfxId.Bubble:
                    return Clip("bubble", Render(0.14f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (500 + t * 5200) / SR;
                        return Mathf.Sin(ph) * Env(t, 0.004f, 0.035f) * 0.5f;
                    }));
                case SfxId.Coin:
                    return Clip("coin", Render(0.45f, (t, i) =>
                    {
                        float f = t < 0.07f ? 988 : 1319;
                        return (Sq(f * t) * 0.3f + Mathf.Sin(2 * Mathf.PI * f * 2 * t) * 0.2f) * Env(t < 0.07f ? t : t - 0.07f, 0.002f,
                            0.12f) * 0.6f;
                    }));
                case SfxId.Cash:
                    return Clip("cash", Render(0.7f, (t, i) =>
                    {
                        float a = Mathf.Sin(2 * Mathf.PI * 1568 * t) * Env(t, 0.002f, 0.2f)
                            + Mathf.Sin(2 * Mathf.PI * 2093 * t) * Env(Mathf.Max(0, t - 0.08f), 0.002f, 0.25f) * (t > 0.08f ? 1 : 0);
                        float ch = Rnd() * Env(t, 0.001f, 0.03f) * 0.4f;
                        return a * 0.45f + ch;
                    }));
                case SfxId.Ding:
                    return Clip("ding", Render(1.1f, (t, i) =>
                        (Mathf.Sin(2 * Mathf.PI * 1760 * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 2637 * t) * 0.3f * Mathf.Exp(-t * 6)
                            + Mathf.Sin(2 * Mathf.PI * 3520 * t) * 0.15f * Mathf.Exp(-t * 9)) * Env(t, 0.002f, 0.35f) * 0.55f));
                case SfxId.Sparkle:
                    return Clip("sparkle", Render(0.6f, (t, i) =>
                    {
                        float s = 0;
                        for (int k = 0; k < 5; k++)
                        {
                            float st = t - k * 0.07f;
                            if (st > 0) s += Mathf.Sin(2 * Mathf.PI * (2000 + k * 380) * st) * Mathf.Exp(-st * 18);
                        }
                        return s * 0.25f;
                    }));
                case SfxId.LevelUp:
                    return Clip("levelup", Render(1.2f, (t, i) =>
                    {
                        float[] notes = { 523, 659, 784, 1047 };
                        int k = Mathf.Min(3, (int)(t / 0.1f));
                        float st = t - k * 0.1f;
                        float f = notes[k];
                        float e = k == 3 ? Env(st, 0.003f, 0.4f) : Env(st, 0.003f, 0.07f);
                        return (Sq(f * t) * 0.25f + Mathf.Sin(2 * Mathf.PI * f * t) * 0.3f) * e;
                    }));
                case SfxId.Notify:
                    return Clip("notify", Render(0.35f, (t, i) =>
                    {
                        float f = t < 0.12f ? 880 : 1320;
                        float st = t < 0.12f ? t : t - 0.12f;
                        return Mathf.Sin(2 * Mathf.PI * f * t) * Env(st, 0.003f, 0.06f) * 0.5f;
                    }));
                case SfxId.Equip:
                    return Clip("equip", Render(0.18f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.25f;
                        return (lp * Env(t, 0.002f, 0.03f) + Mathf.Sin(2 * Mathf.PI * 700 * t) * Env(t, 0.002f, 0.02f) * 0.3f) * 0.8f;
                    }));
                case SfxId.HighFive:
                    return Clip("highfive", Render(0.5f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.6f;
                        float slap = lp * Env(t, 0.0005f, 0.025f) * 1.2f;
                        float chime = Mathf.Sin(2 * Mathf.PI * 1318 * t) * Env(Mathf.Max(0, t - 0.03f), 0.003f, 0.15f) * 0.3f
                            + Mathf.Sin(2 * Mathf.PI * 1975 * t) * Env(Mathf.Max(0, t - 0.08f), 0.003f, 0.15f) * 0.25f;
                        return slap + chime;
                    }));
                case SfxId.Slap:
                    return Clip("slap", Render(0.3f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.5f;
                        ph += 2 * Mathf.PI * (180 - t * 200) / SR;
                        return lp * Env(t, 0.0005f, 0.03f) * 1.1f + Mathf.Sin(ph) * Env(t, 0.002f, 0.08f) * 0.5f;
                    }));
                case SfxId.Jump:
                    return Clip("jump", Render(0.15f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (200 + t * 900) / SR;
                        return Mathf.Sin(ph) * Env(t, 0.003f, 0.05f) * 0.25f;
                    }));
                case SfxId.Pick:
                    return Clip("pick", Render(0.12f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (300 + t * 1500) / SR;
                        return Tri(ph) * Env(t, 0.002f, 0.035f) * 0.5f;
                    }));
                case SfxId.Place:
                    return Clip("place", Render(0.2f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.12f;
                        ph += 2 * Mathf.PI * (160 - t * 300) / SR;
                        return lp * Env(t, 0.001f, 0.03f) * 1.4f + Mathf.Sin(ph) * Env(t, 0.002f, 0.05f) * 0.6f;
                    }));
                case SfxId.Thud:
                    return Clip("thud", Render(0.3f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.06f;
                        ph += 2 * Mathf.PI * (110 - t * 150) / SR;
                        return lp * Env(t, 0.001f, 0.05f) * 2f + Mathf.Sin(ph) * Env(t, 0.002f, 0.09f) * 0.8f;
                    }));
                case SfxId.Pocket:
                    return Clip("pocket", Render(0.3f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.3f;
                        return lp * Env(t, 0.03f, 0.06f) * 0.5f * (1 + Mathf.Sin(t * 90)) * 0.6f;
                    }));
                case SfxId.Pop:
                    return Clip("pop", Render(0.12f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (900 * Mathf.Exp(-t * 30) + 200) / SR;
                        return Mathf.Sin(ph) * Env(t, 0.001f, 0.03f) * 0.7f;
                    }));
                case SfxId.Sad:
                    return Clip("sad", Render(1.1f, (t, i) =>
                    {
                        float[] f = { 392, 370, 349, 311 };
                        int k = Mathf.Min(3, (int)(t / 0.22f));
                        float st = t - k * 0.22f;
                        float vib = 1 + (k == 3 ? Mathf.Sin(t * 30) * 0.02f : 0);
                        ph += 2 * Mathf.PI * f[k] * vib / SR;
                        return (Saw(ph) * 0.3f) * (k == 3 ? Env(st, 0.01f, 0.35f) : Env(st, 0.01f, 0.18f)) * 0.5f;
                    }));
                case SfxId.Error:
                    return Clip("error",
                        Render(0.25f,
                            (t, i) => Sq(180 * t) * Env(t, 0.003f, 0.08f) * 0.25f
                                + Sq(140 * t) * Env(Mathf.Max(0, t - 0.1f), 0.003f, 0.08f) * 0.2f * (t > 0.1f ? 1 : 0)));
                case SfxId.Screw:
                case SfxId.Unscrew:
                    {
                        bool up = id == SfxId.Screw;
                        return Clip(up ? "screw" : "unscrew", Render(0.45f, (t, i) =>
                        {
                            float tick = Mathf.Repeat(t * 22, 1);
                            float n = Rnd();
                            float c = n * Mathf.Exp(-tick * 30) * 0.5f;
                            ph += 2 * Mathf.PI * ((up ? 900 + t * 600 : 1400 - t * 600)) / SR;
                            return c + Mathf.Sin(ph) * Mathf.Exp(-tick * 25) * 0.12f;
                        }));
                    }
                case SfxId.Whoosh:
                    return Clip("whoosh", Render(0.32f, (t, i) =>
                    {
                        float n = Rnd();
                        float k = 0.03f + 0.25f * Mathf.Sin(t / 0.32f * Mathf.PI);
                        lp += (n - lp) * k;
                        lp2 += (lp - lp2) * k;
                        return lp2 * Mathf.Sin(t / 0.32f * Mathf.PI) * 1.4f;
                    }));
                case SfxId.Splash:
                    return Clip("splash", Render(0.7f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.35f;
                        float body = (n - lp) * Env(t, 0.005f, 0.18f) * 0.6f;
                        float drops = 0;
                        for (int k = 0; k < 6; k++)
                        {
                            float st = t - 0.05f - k * 0.07f;
                            if (st > 0) drops += Mathf.Sin(2 * Mathf.PI * (700 + k * 210 + st * 3000) * st) * Mathf.Exp(-st * 45) * 0.25f;
                        }
                        return body + drops;
                    }));
                case SfxId.Squeak: // a sponge on glass that is already clean: two quick chirps
                    return Clip("squeak", Render(0.24f, (t, i) =>
                    {
                        float k = t < 0.1f ? t / 0.1f : (t - 0.115f) / 0.125f;
                        if (k < 0f || k > 1f) return 0f;
                        float fr = t < 0.1f ? 1180f + 520f * k : 1420f + 430f * Mathf.Sin(k * 2.6f);
                        float s = Mathf.Sin(2f * Mathf.PI * fr * t + 2.2f * Mathf.Sin(2f * Mathf.PI * 61f * t));
                        return (s * 0.55f + s * s * s * 0.3f) * Mathf.Sin(k * Mathf.PI) * 0.6f;
                    }));
                case SfxId.Squish: // wet sponge being wrung out
                    return Clip("squish", Render(0.5f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.25f;
                        lp2 += (lp - lp2) * 0.3f;
                        float gl = Mathf.Sin(2 * Mathf.PI * (180 + 260 * t) * t) * Mathf.Max(0, Mathf.Sin(t * 70)) * 0.25f;
                        return (lp2 * 1.8f + gl) * Env(t, 0.04f, 0.16f);
                    }));
                case SfxId.Clack: // magnet snapping onto glass
                    return Clip("clack", Render(0.16f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.6f;
                        ph += 2 * Mathf.PI * 2300 / SR;
                        return (n - lp) * Env(t, 0.0005f, 0.008f) * 0.9f + Mathf.Sin(ph) * Env(t, 0.001f, 0.025f) * 0.3f
                            + Mathf.Sin(ph * 0.41f) * Env(t, 0.001f, 0.04f) * 0.25f;
                    }));
                case SfxId.Tug: // hose pulled tight: rubbery thump + creak
                    return Clip("tug", Render(0.35f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (70 + 40 * Mathf.Exp(-t * 20)) / SR;
                        float creak = Saw(t * 2 * Mathf.PI * (210 + Mathf.Sin(t * 50) * 30)) * Env(Mathf.Max(0, t - 0.03f), 0.01f, 0.08f)
                            * 0.12f;
                        return Mathf.Sin(ph) * Env(t, 0.003f, 0.08f) * 0.9f + creak;
                    }));
                case SfxId.Reel: // hose winding back onto the reel: ratchet clicks
                    return Clip("reel", Render(0.9f, (t, i) =>
                    {
                        float rate = 26 - t * 12;
                        float tick = Mathf.Repeat(t * rate, 1);
                        float n = Rnd();
                        lp += (n - lp) * 0.5f;
                        return ((n - lp) * Mathf.Exp(-tick * 40) * 0.6f
                            + Mathf.Sin(2 * Mathf.PI * 1700 * t) * Mathf.Exp(-tick * 50) * 0.15f) * Env(t, 0.01f, 0.5f);
                    }));
                case SfxId.Gravel: // gravel rattling down a tube
                    return Clip("gravel", Render(0.6f, (t, i) =>
                    {
                        float n = Rnd();
                        float hit = rng.NextDouble() < 0.004 ? 1f : 0f;
                        lp = lp * 0.97f + hit * (0.5f + (float)rng.NextDouble() * 0.5f);
                        return n * lp * 0.8f * Env(t, 0.01f, 0.3f);
                    }));
                case SfxId.Horn: // a two-tone van horn: "meep meep"
                    return Clip("horn", Render(0.55f, (t, i) =>
                    {
                        float on = (t < 0.2f ? 1f : 0f) + (t > 0.27f && t < 0.5f ? 1f : 0f);
                        float g = Mathf.Clamp01(Mathf.Min(t, Mathf.Abs(t - 0.27f)) * 200f) * on;
                        float w = 2 * Mathf.PI * t;
                        float v = Saw(w * 392f) * 0.3f + Saw(w * 494f) * 0.26f + Mathf.Sin(w * 196f) * 0.2f;
                        lp += (v - lp) * 0.35f;
                        return lp * g * 0.9f;
                    }));
                case SfxId.Door: // a car door: latch click + thunk
                    return Clip("door", Render(0.3f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.12f;
                        ph += 2 * Mathf.PI * (110 - t * 120) / SR;
                        float latch = Mathf.Sin(2 * Mathf.PI * 2400 * t) * Env(t, 0.001f, 0.006f) * 0.3f;
                        return lp * Env(t, 0.002f, 0.05f) * 1.4f + Mathf.Sin(ph) * Env(t, 0.003f, 0.07f) * 0.7f + latch;
                    }));
                case SfxId.Trumpet: // an elephant
                    return Clip("trumpet", Render(1.1f, (t, i) =>
                    {
                        float f = 330f + 260f * Mathf.Clamp01(t * 5f) - 170f * Mathf.Clamp01((t - 0.55f) * 2f) + 16f * Mathf.Sin(t * 58f);
                        ph += 2 * Mathf.PI * f / SR;
                        float v = Saw(ph) * 0.42f + Saw(ph * 1.5f) * 0.16f + Rnd() * 0.12f;
                        lp += (v - lp) * 0.3f;
                        return lp * Mathf.Clamp01(t * 14f) * Mathf.Clamp01((1.1f - t) * 3.5f) * 0.85f;
                    }));
                case SfxId.Roar: // a lion
                    return Clip("roar", Render(1.7f, (t, i) =>
                    {
                        float f = 118f - 44f * Mathf.Clamp01(t * 0.8f) + 8f * Mathf.Sin(t * 31f);
                        ph += 2 * Mathf.PI * f / SR;
                        float v = Saw(ph) * 0.5f * (0.7f + 0.3f * Mathf.Sin(t * 170f)) + Rnd() * 0.5f;
                        lp += (v - lp) * 0.11f;
                        lp2 += (lp - lp2) * 0.5f;
                        return lp2 * Mathf.Clamp01(t * 6f) * Mathf.Clamp01((1.7f - t) * 1.6f) * 1.9f;
                    }));
                case SfxId.Chatter: // monkeys: "ooh ooh aah aah"
                    return Clip("chatter", Render(0.95f, (t, i) =>
                    {
                        float k = Mathf.Repeat(t, 0.19f) / 0.19f;
                        int n = (int)(t / 0.19f);
                        float f = (n < 2 ? 420f : 640f) + (n < 2 ? 160f : 300f) * Mathf.Sin(k * Mathf.PI);
                        ph += 2 * Mathf.PI * f / SR;
                        float v = Mathf.Sin(ph) * 0.5f + Mathf.Sin(ph * 2f) * 0.2f + Rnd() * 0.05f;
                        return v * Mathf.Pow(Mathf.Sin(k * Mathf.PI), 1.4f) * 0.7f * Mathf.Clamp01((0.95f - t) * 12f);
                    }));
                case SfxId.Pump: // squeezing a rubber priming bulb
                    return Clip("pump", Render(0.25f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.15f;
                        ph += 2 * Mathf.PI * (300 - t * 500) / SR;
                        return lp * Env(t, 0.02f, 0.06f) * 1.6f + Mathf.Sin(ph) * Env(t, 0.01f, 0.05f) * 0.25f;
                    }));
                case SfxId.Catch:
                    return Clip("catch", Render(0.4f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.3f;
                        float sp = (n - lp) * Env(t, 0.003f, 0.07f) * 0.5f;
                        float bl = Mathf.Sin(2 * Mathf.PI * (600 + t * 1400) * t) * Env(Mathf.Max(0, t - 0.05f), 0.005f, 0.08f) * 0.35f;
                        return sp + bl;
                    }));
                case SfxId.Step:
                    return Clip("step", Render(0.09f, (t, i) =>
                    {
                        float n = Rnd();
                        lp += (n - lp) * 0.18f;
                        ph += 2 * Mathf.PI * 90 / SR;
                        return lp * Env(t, 0.001f, 0.018f) * 1.2f + Mathf.Sin(ph) * Env(t, 0.001f, 0.025f) * 0.4f;
                    }));
                case SfxId.Talk:
                    return Clip("talk", Render(0.5f, (t, i) =>
                    {
                        // gibberish "blah blah" with formant-ish wobble
                        float syl = Mathf.Repeat(t * 9, 1);
                        int k = (int)(t * 9);
                        float f = 180 + ((k * 37) % 5) * 40;
                        ph += 2 * Mathf.PI * f / SR;
                        float v = Saw(ph) * 0.5f + Mathf.Sin(ph * 3) * 0.3f;
                        lp += (v - lp) * 0.2f;
                        return lp * Mathf.Sin(syl * Mathf.PI) * 0.5f * (t < 0.45f ? 1 : 0);
                    }));
                case SfxId.Open:
                    return Clip("open", Render(0.2f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (500 + t * 2400) / SR;
                        return Mathf.Sin(ph) * Env(t, 0.004f, 0.05f) * 0.35f;
                    }));
                case SfxId.Close:
                    return Clip("close", Render(0.2f, (t, i) =>
                    {
                        ph += 2 * Mathf.PI * (900 - t * 2400) / SR;
                        return Mathf.Sin(ph) * Env(t, 0.004f, 0.05f) * 0.35f;
                    }));
            }
            return Clip("none", new float[64]);
        }

        static float Sq(float cycles) => Mathf.Repeat(cycles, 1) < 0.5f ? 1 : -1;
        static float Saw(float ph) => Mathf.Repeat(ph / (2 * Mathf.PI), 1) * 2 - 1;

        static float Tri(float ph)
        {
            float x = Mathf.Repeat(ph / (2 * Mathf.PI), 1);
            return 4 * Mathf.Abs(x - 0.5f) - 1;
        }

        static AudioClip LoopClip(string name, float len, Gen g)
        {
            int n = (int)(len * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = g(i / (float)SR, i);
            // crossfade the end into the start so it loops seamlessly
            int f = SR / 10;
            for (int i = 0; i < f; i++) { float a = i / (float)f; d[i] = d[i] * a + d[n - f + i] * (1 - a); }
            var trimmed = new float[n - f];
            Array.Copy(d, trimmed, n - f);
            return Clip(name, trimmed);
        }

        static AudioClip MakeScrub()
        {
            float lp = 0, lp2 = 0;
            return LoopClip("scrub", 1.6f, (t, i) =>
            {
                float n = Rnd();
                lp += (n - lp) * 0.35f;
                lp2 += (lp - lp2) * 0.5f;
                float stroke = 0.55f + 0.45f * Mathf.Sin(t * 2 * Mathf.PI * 5f) * Mathf.Sin(t * 2 * Mathf.PI * 1.25f + 1);
                float squeak =
                    Mathf.Sin(2 * Mathf.PI * (1800 + 300 * Mathf.Sin(t * 13)) * t)
                        * Mathf.Max(0, Mathf.Sin(t * 2 * Mathf.PI * 2.5f) - 0.85f) * 2f;
                return ((n - lp2) * 0.6f * stroke + squeak * 0.15f) * 0.7f;
            });
        }

        static AudioClip MakeHose()
        {
            float lp = 0, lp2 = 0;
            return LoopClip("hose", 2f, (t, i) =>
            {
                float n = Rnd();
                lp += (n - lp) * 0.2f;
                lp2 += (lp - lp2) * 0.2f;
                float gurgle =
                    Mathf.Sin(2 * Mathf.PI * (240 + 80 * Mathf.PerlinNoise(t * 9, 0)) * t) * 0.15f * Mathf.PerlinNoise(t * 14, 3);
                return lp2 * 1.6f + gurgle + (n - lp) * 0.15f;
            });
        }

        static AudioClip MakeWasher()
        {
            float lp = 0, ph = 0;
            return LoopClip("washer", 2f, (t, i) =>
            {
                float n = Rnd();
                lp += (n - lp) * 0.55f;
                ph += 2 * Mathf.PI * 62 / SR;
                float motor = (Saw(ph) * 0.25f + Mathf.Sin(ph * 2) * 0.2f);
                return (n - lp * 0.3f) * 0.45f + motor * 0.5f;
            });
        }

        static AudioClip MakeSwish()
        {
            float lp = 0, lp2 = 0;
            return LoopClip("swish", 1.8f, (t, i) =>
            {
                float n = Rnd();
                lp += (n - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.08f;
                float bub =
                    Mathf.Sin(2 * Mathf.PI * (500 + 300 * Mathf.PerlinNoise(t * 20, 7)) * t)
                        * Mathf.Max(0, Mathf.PerlinNoise(t * 16, 9) - 0.55f) * 0.5f;
                return lp2 * 3f * (0.6f + 0.4f * Mathf.Sin(t * 2 * Mathf.PI * 1.1f)) + bub;
            });
        }

        /// <summary>The van's engine howling in neutral: four lumpy cylinders, a rasping exhaust and the whine of the belts.</summary>
        static AudioClip MakeRev()
        {
            float lp = 0, lp2 = 0;
            return LoopClip("rev", 1f, (t, i) =>
            {
                float w = 2 * Mathf.PI * t, v = 0;
                for (int k = 0; k < 4; k++)
                {
                    float f = Mathf.Repeat(t * 24f + k * 0.25f + (k == 2 ? 0.02f : 0), 1f);
                    v += Mathf.Exp(-f * 11f) * (k == 1 ? 0.8f : 1f);
                }
                v = v * 0.75f - 0.42f + Saw(w * 96f) * 0.28f + Saw(w * 192f) * 0.12f + Rnd() * 0.16f;
                v = (float)System.Math.Tanh(v * 1.8f);
                lp += (v - lp) * 0.3f;
                lp2 += (lp - lp2) * 0.55f;
                return lp2 * 0.7f + Mathf.Sin(w * 768f) * 0.018f;
            });
        }

        static AudioClip MakeEngine()
        {
            float lp = 0, lp2 = 0;
            return LoopClip("engine", 1f, (t, i) =>
            {
                float n = Rnd();
                lp += (n - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.2f;
                float w = 2 * Mathf.PI * t;
                return Saw(w * 60) * 0.22f + Saw(w * 120) * 0.12f + Mathf.Sin(w * 30) * 0.25f + lp2 * 1.6f + Saw(w * 240) * 0.04f;
            });
        }

        static AudioClip MakeToyMotor()
        {
            float lp = 0, ph = 0;
            return LoopClip("toymotor", 1f, (t, i) =>
            {
                // a little electric motor under water: a buzzy whine with a gurgle on top
                float n = Rnd();
                lp += (n - lp) * 0.05f;
                ph += 2 * Mathf.PI * 190 / SR;
                float gurgle =
                    Mathf.Sin(2 * Mathf.PI * (240 + 120 * Mathf.PerlinNoise(t * 8, 3)) * t) * 0.1f * Mathf.PerlinNoise(t * 14, 4);
                return Saw(ph) * 0.16f + Tri(ph * 2) * 0.1f + Mathf.Sin(ph * 0.5f) * 0.18f + lp * 0.9f + gurgle;
            });
        }

        static AudioClip MakeSiren()
        {
            float ph = 0;
            return LoopClip("siren", 2f, (t, i) =>
            {
                float f = 700 + 450 * (0.5f - 0.5f * Mathf.Cos(t * Mathf.PI)); // a slow wail up and down
                ph += 2 * Mathf.PI * f / SR;
                return (Mathf.Sin(ph) * 0.6f + Tri(ph * 2) * 0.12f) * 0.7f;
            });
        }

        static AudioClip MakeVac()
        {
            float lp = 0, ph = 0;
            return LoopClip("vac", 2f, (t, i) =>
            {
                float n = Rnd();
                lp += (n - lp) * 0.1f;
                ph += 2 * Mathf.PI * 140 / SR;
                float slurp =
                    Mathf.Sin(2 * Mathf.PI * (300 + 200 * Mathf.PerlinNoise(t * 6, 1)) * t) * 0.12f * Mathf.PerlinNoise(t * 10, 2);
                return lp * 1.3f + Mathf.Sin(ph) * 0.15f + Tri(ph * 2) * 0.05f + slurp;
            });
        }
    }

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

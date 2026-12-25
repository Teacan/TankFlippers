using System.Collections.Generic;
using UnityEngine;

namespace TF
{
    /// <summary>What people sound like when they talk: a language nobody speaks. Every written word always turns into the same soft
    /// syllables ("fish" sounds the same in every sentence and out of every mouth), spoken by a small voice made of a humming throat
    /// and four resonances of the mouth. Rendered on another thread, one clip per sentence.</summary>
    public class Voice : MonoBehaviour
    {
        /// <summary>One person's throat.</summary>
        public struct Throat
        {
            /// <summary>Hz of the voice, size of the mouth (1 = a grown-up, bigger = a smaller head), syllables' length (1 = normal), air
            /// in the voice 0..1, gravel in it 0..1, how much the tune goes up and down.</summary>
            public float pitch, mouth, slow, air, rasp, tune;
        }

        const int SR = 22050;

        class Talk
        {
            public System.Threading.Tasks.Task<float[]> work;
            public Transform who;
            public Vector3 at;
            public float vol;
        }

        class Source
        {
            public AudioSource s;
            public Transform who;
            public Vector3 up;
        }

        static Voice host;
        readonly List<Talk> waiting = new List<Talk>();
        readonly List<Source> sources = new List<Source>();

        /// <summary>A throat to go with a body: bearded men rumble,
        /// small and slim people sound brighter; the rest is luck (`seed`).</summary>
        public static Throat Of(CharLook l, int seed)
        {
            float R(int i) => Tex.Hash(seed, i * 13 + 5, 77);
            bool beard = l != null && l.extra == 1, longHair = l != null && (l.hair_ == 2 || l.hair_ == 4), old = l != null && l.extra == 6;
            float tall = l != null ? l.height : 1f, wide = l != null ? l.width + l.belly * 0.4f : 1f;
            float p = beard ? Mathf.Lerp(88f, 118f, R(1)) : longHair || old ? Mathf.Lerp(178f, 250f, R(1)) : Mathf.Lerp(112f, 205f, R(1));
            p *= Mathf.Pow(1f / Mathf.Clamp(tall, 0.6f, 1.4f), 0.9f) / Mathf.Pow(Mathf.Clamp(wide, 0.8f, 1.6f), 0.35f);
            return new Throat
            {
                pitch = Mathf.Clamp(p, 74f, 330f),
                mouth = Mathf.Clamp(Mathf.Lerp(0.93f, 1.24f, Mathf.InverseLerp(85f, 260f, p)) + (R(2) - 0.5f) * 0.1f, 0.86f, 1.36f),
                slow = Mathf.Lerp(0.86f, 1.2f, R(3)) * (old ? 1.12f : 1f),
                air = Mathf.Lerp(0.05f, 0.3f, R(4)),
                rasp = beard ? 0.35f : R(5) < 0.2f ? 0.4f : 0.08f,
                tune = Mathf.Lerp(0.7f, 1.35f, R(6)),
            };
        }

        /// <summary>A body says something: with the voice that goes with it, nodding along.</summary>
        public static void Say(CharRig rig, string text, int seed, float vol = 0.9f)
        {
            if (rig == null) return;
            var t = Of(rig.made, seed);
            rig.talkT = Mathf.Clamp(text.Length * 0.055f, 0.5f, 2.6f) * t.slow;
            Say(rig.transform, rig.height * 0.92f, text, t, vol);
        }

        /// <summary>Somebody says something: `who` = the body it comes from (it follows them).</summary>
        public static void Say(Transform who, float headY, string text, Throat t, float vol = 1f)
        {
            if (string.IsNullOrEmpty(text) || who == null) return;
            if (host == null)
            {
                var go = new GameObject("Voices");
                DontDestroyOnLoad(go);
                host = go.AddComponent<Voice>();
            }
            var cam = PlayerController.Cam;
            // (too far away to hear)
            if (cam != null && (cam.transform.position - who.position).sqrMagnitude > 24f * 24f) return;
            if (host.waiting.Count > 3) return;
            host.waiting.Add(new Talk { work = System.Threading.Tasks.Task.Run(() => Render(text, t)), who = who, at = Vector3.up * headY,
                vol = vol });
        }

        void Update()
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var w = waiting[i];
                if (!w.work.IsCompleted) continue;
                waiting.RemoveAt(i);
                if (w.work.IsFaulted || w.who == null || w.work.Result.Length < 100) continue;
                // the same mouth says one thing at a time
                Source src = null;
                foreach (var s in sources) if (s.who == w.who) src = s;
                if (src == null) foreach (var s in sources) if (!s.s.isPlaying) { src = s; break; }
                if (src == null)
                {
                    if (sources.Count >= 6) continue;
                    src = new Source { s = NewSource() };
                    sources.Add(src);
                }
                if (src.s.clip != null) Destroy(src.s.clip);
                var d = w.work.Result;
                var clip = AudioClip.Create("talk", d.Length, 1, SR, false);
                clip.SetData(d, 0);
                src.who = w.who;
                src.up = w.at;
                src.s.transform.position = w.who.position + w.at;
                src.s.clip = clip;
                src.s.volume = w.vol * Options.MasterVol * Options.SfxVol;
                src.s.Play();
            }
            foreach (var s in sources) if (s.s.isPlaying && s.who != null) s.s.transform.position = s.who.position + s.up;
        }

        AudioSource NewSource()
        {
            var g = new GameObject("Mouth");
            g.transform.SetParent(transform);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.6f;
            s.maxDistance = 20f;
            s.dopplerLevel = 0;
            return s;
        }

        // ------------------------------------------------------------------ the language
        struct Seg
        {
            public float len, f1, f2, f3, voice, noise, noiseF, pitch;
        }

        static readonly float[][] Vowels =
        {
            new[] { 700f, 1180f, 2500f }, // a
            new[] { 480f, 1880f, 2520f }, // e
            new[] { 310f, 2180f, 2900f }, // i
            new[] { 460f, 840f, 2450f },  // o
            new[] { 330f, 760f, 2300f },  // u
            new[] { 400f, 1480f, 2250f }, // ö
        };
        const string Onsets = "lmnvbdgwyhslmnbkrt";

        static uint HashOf(string s)
        {
            uint h = 2166136261;
            foreach (char c in s) h = (h ^ c) * 16777619;
            h ^= h >> 13;
            h *= 0x5bd1e995;
            return h ^ h >> 15;
        }

        /// <summary>The sound of a sentence, 1 = full scale.</summary>
        public static float[] Render(string text, Throat t)
        {
            var segs = new List<Seg>(96);
            // sentence by sentence, at most about nine words: nobody wants to hear all of it
            var words = new List<(string w, char end)>();
            var sb = new System.Text.StringBuilder();
            bool tag = false;
            foreach (char c0 in text + " ")
            {
                char c = char.ToLowerInvariant(c0);
                if (c == '<') tag = true;
                if (tag) { if (c == '>') tag = false; continue; }
                if (char.IsLetterOrDigit(c)) { sb.Append(c); continue; }
                if (c == '\'') continue;
                if (sb.Length > 0) { words.Add((sb.ToString(), c)); sb.Clear(); }
                else if (words.Count > 0 && c != ' ') words[words.Count - 1] = (words[words.Count - 1].w, c);
            }
            if (words.Count == 0) return new float[0];
            bool shout = text.IndexOf('!') >= 0;
            int most = shout ? 7 : 9, n = Mathf.Min(words.Count, most);
            char last = words[words.Count - 1].end;
            for (int i = 0; i < n; i++)
            {
                var (w, end) = words[i];
                uint h = HashOf(w);
                int syl = w.Length <= 3 ? 1 : w.Length <= 7 ? 2 : 3, stress = (int)(h >> 27) % syl;
                float at = i / (float)Mathf.Max(1, n - 1);
                for (int k = 0; k < syl; k++)
                {
                    uint q = h * (uint)(k * 2 + 1) ^ h >> (k * 5 + 3);
                    q ^= q >> 11;
                    // the tune: down over the sentence, up on the stressed syllable, up at the end of a question
                    float p = 1.08f - 0.17f * at + (k == stress ? 0.13f : 0f) * t.tune + ((q >> 9 & 15) / 15f - 0.5f) * 0.12f * t.tune;
                    if (i == n - 1 && last == '?') p += 0.1f + 0.22f * (k + 1f) / syl;
                    if (shout) p = 1.12f + (p - 0.96f) * 1.35f;
                    Syllable(segs, Onsets[(int)(q % (uint)Onsets.Length)], Vowels[(int)((q >> 5) % 6)],
                        (q >> 13 & 7) < 2 ? Vowels[(int)((q >> 17) % 6)] : null, k == syl - 1 ? (int)(q >> 20 & 7) : 7,
                        p, (k == stress ? 1.2f : 0.86f) * (i == n - 1 && k == syl - 1 ? 1.45f : 1f) * t.slow * (shout ? 0.9f : 1f));
                }
                if (i < n - 1 && end != ' ' && end != '-') segs.Add(new Seg { len = 0.15f * t.slow, f1 = 450, f2 = 1300, f3 = 2400,
                    pitch = 1f });
            }
            return Speak(segs, t, shout ? 1f : 0.85f);
        }

        static void Syllable(List<Seg> o, char on, float[] v, float[] glide, int coda, float p, float len)
        {
            void S(float l, float f1, float f2, float f3, float voice, float noise = 0, float nf = 3000) =>
                o.Add(new Seg { len = l, f1 = f1, f2 = f2, f3 = f3, voice = voice, noise = noise, noiseF = nf, pitch = p });
            switch (on)
            {
                case 'l': S(0.055f * len, 340, 1150, 2650, 0.55f); break;
                case 'r': S(0.05f * len, 360, 1080, 1500, 0.55f); break;
                case 'm': S(0.065f * len, 250, 950, 2200, 0.42f); break;
                case 'n': S(0.055f * len, 260, 1500, 2350, 0.42f); break;
                case 'w': S(0.055f * len, 300, 640, 2200, 0.6f); break;
                case 'y': S(0.05f * len, 280, 2150, 2900, 0.55f); break;
                case 'v': S(0.055f * len, 300, 1050, 2250, 0.4f, 0.05f, 3600); break;
                case 'h': S(0.05f * len, v[0], v[1], v[2], 0.05f, 0.16f, v[1]); break;
                case 's': S(0.085f * len, 320, 1500, 2500, 0f, 0.2f, 2900); break; // ("sh")
                case 'b':
                case 'd':
                case 'g':
                {
                    float f2 = on == 'b' ? 850 : on == 'd' ? 1750 : 1350;
                    S(0.035f, 220, f2, 2300, 0.14f);
                    S(0.012f, 300, f2, 2400, 0.4f, 0.13f, f2 * 1.5f);
                    break;
                }
                default: // k, t
                {
                    float f2 = on == 't' ? 1800 : 1500;
                    S(0.04f, 260, f2, 2400, 0f);
                    S(0.022f, 300, f2, 2500, 0.05f, 0.22f, on == 't' ? 3600 : 1900);
                    break;
                }
            }
            S(0.115f * len, v[0], v[1], v[2], 1f);
            if (glide != null) S(0.075f * len, glide[0], glide[1], glide[2], 0.85f);
            if (coda == 0) S(0.06f * len, 260, 1400, 2300, 0.38f);      // n
            else if (coda == 1) S(0.06f * len, 350, 1000, 2600, 0.45f); // l
            else if (coda == 2) S(0.07f * len, 340, 1500, 2500, 0.05f, 0.12f, 2700); // sh
            else if (coda == 3) S(0.065f * len, 250, 900, 2200, 0.38f); // m
        }

        // ------------------------------------------------------------------ throat and mouth
        struct Reso
        {
            float a, b, c, y1, y2;

            public void Tune(float f, float bw)
            {
                float r = Mathf.Exp(-Mathf.PI * bw / SR);
                c = -r * r;
                b = 2f * r * Mathf.Cos(2f * Mathf.PI * Mathf.Min(f, SR * 0.45f) / SR);
                a = 1f - b - c;
            }

            public float Run(float x)
            {
                float y = a * x + b * y1 + c * y2 + 1e-18f;
                y2 = y1;
                y1 = y;
                return y;
            }
        }

        static float[] Speak(List<Seg> segs, Throat t, float loud)
        {
            float total = 0.12f;
            foreach (var s in segs) total += s.len;
            int n = (int)((total + 0.35f) * SR);
            var d = new float[n];
            var rng = new System.Random((int)(t.pitch * 100f) + segs.Count);
            float Rnd() => (float)rng.NextDouble() * 2f - 1f;
            Reso r1 = default, r2 = default, r3 = default, r4 = default, rn = default;
            float f1 = 450, f2 = 1300, f3 = 2400, voice = 0, noise = 0, nf = 2500, pitch = 1f, ph = 0, last = 0, wob = 0, jit = 0,
                gate = 1, lp = 0;
            int seg = 0;
            float left = segs[0].len + 0.02f;
            const int Block = 48;
            float kF = 1f - Mathf.Exp(-Block / (0.02f * SR)), kA = 1f - Mathf.Exp(-Block / (0.009f * SR)),
                kP = 1f - Mathf.Exp(-Block / (0.05f * SR));
            for (int i = 0; i < n; i++)
            {
                if (i % Block == 0)
                {
                    left -= Block / (float)SR;
                    while (left <= 0 && seg < segs.Count) { seg++; if (seg < segs.Count) left += segs[seg].len; }
                    var s = seg < segs.Count ? segs[seg] : new Seg { f1 = f1, f2 = f2, f3 = f3, noiseF = nf, pitch = pitch * 0.96f };
                    f1 += (s.f1 - f1) * kF;
                    f2 += (s.f2 - f2) * kF;
                    f3 += (s.f3 - f3) * kF;
                    nf += (s.noiseF - nf) * 0.5f;
                    voice += (s.voice - voice) * kA;
                    noise += (s.noise - noise) * kA;
                    pitch += (s.pitch - pitch) * kP;
                    r1.Tune(f1 * t.mouth, 75f + t.air * 60f);
                    r2.Tune(f2 * t.mouth, 95f + t.air * 60f);
                    r3.Tune(f3 * t.mouth, 150f);
                    r4.Tune(3500f * t.mouth, 260f);
                    rn.Tune(nf * t.mouth, 900f);
                    wob += (Rnd() - wob) * 0.12f;
                }
                // the throat opens slowly and falls shut: that is the buzz
                float f0 = t.pitch * pitch * (1f + wob * 0.03f + jit * 0.02f * (1f + t.rasp * 4f)
                    + 0.012f * Mathf.Sin(i * 2f * Mathf.PI * 5.2f / SR));
                ph += f0 / SR;
                if (ph >= 1f)
                {
                    ph -= 1f;
                    jit = Rnd();
                    gate = t.rasp > 0.2f && rng.NextDouble() < t.rasp * 0.3f ? 0.55f : 1f;
                }
                float g = ph < 0.42f ? ph / 0.42f * (ph / 0.42f) * (3f - 2f * ph / 0.42f)
                    : ph < 0.6f ? 1f - (ph - 0.42f) / 0.18f * ((ph - 0.42f) / 0.18f) : 0f;
                float buzz = (g - last) * 5f * gate;
                last = g;
                float air = Rnd() * t.air * 0.12f * (0.35f + g);
                float x = (buzz + air) * voice;
                float y = r4.Run(r3.Run(r2.Run(r1.Run(x)))) + rn.Run(Rnd() * noise) * 0.9f;
                // (soft on top: a voice from under a scarf)
                lp += (y - lp) * 0.62f;
                d[i] = lp;
            }
            // a little cave round it
            int e1 = (int)(0.037f * SR), e2 = (int)(0.061f * SR), e3 = (int)(0.093f * SR);
            for (int i = n - 1; i >= e3; i--) d[i] += d[i - e1] * 0.13f + d[i - e2] * 0.1f + d[i - e3] * 0.07f;
            float peak = 0.001f;
            foreach (var v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            float k = 0.8f * loud / peak;
            for (int i = 0; i < n; i++) d[i] *= k * Mathf.Min(1f, Mathf.Min(i / 120f, (n - 1 - i) / 1500f));
            return d;
        }
    }
}

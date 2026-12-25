using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TF;

/// <summary>The voice chat's test bench without Unity: codec in, codec out, numbers. See README.md.</summary>
static class Bench
{
    static float[] Load(string f)
    {
        var b = File.ReadAllBytes(f);
        int at = 12;
        while (System.Text.Encoding.ASCII.GetString(b, at, 4) != "data") at += 8 + BitConverter.ToInt32(b, at + 4);
        int n = Math.Min(BitConverter.ToInt32(b, at + 4), b.Length - at - 8) / 2;
        var o = new float[n];
        for (int i = 0; i < n; i++) o[i] = BitConverter.ToInt16(b, at + 8 + i * 2) / 32768f;
        return o;
    }

    static byte[] Id(string s) => System.Text.Encoding.ASCII.GetBytes(s);

    static void Save(string f, float[] x)
    {
        using var w = new BinaryWriter(File.Create(f));
        w.Write(Id("RIFF")); w.Write(36 + x.Length * 2); w.Write(Id("WAVEfmt "));
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(48000); w.Write(96000); w.Write((short)2); w.Write((short)16);
        w.Write(Id("data")); w.Write(x.Length * 2);
        foreach (var v in x) w.Write((short)Math.Clamp((int)MathF.Round(v * 32768f), -32768, 32767));
    }

    static float[] Through(float[] x, double loss, out double kbit, out int biggest, out double talkKbit)
    {
        var enc = new VoiceCodec.Encoder();
        var dec = new VoiceCodec.Decoder();
        const int L = VoiceCodec.PacketLen;
        var o = new float[x.Length + L];
        var part = new float[L];
        long bytes = 0, talk = 0;
        int packets = 0, loud = 0;
        biggest = 0;
        var rng = new Random(3);
        for (int at = 0; at + L <= x.Length; at += L)
        {
            var d = enc.Pack(x, at, (ushort)packets, false, false);
            bytes += d.Length;
            packets++;
            double e = 0;
            for (int i = 0; i < L; i++) e += x[at + i] * x[at + i];
            if (e / L > 1e-5) { talk += d.Length; loud++; }
            biggest = Math.Max(biggest, d.Length);
            if (rng.NextDouble() < loss) dec.Conceal(part); else dec.Unpack(d, part);
            Array.Copy(part, 0, o, at, L);
        }
        kbit = bytes * 8.0 / (packets * L / 48000.0) / 1000;
        talkKbit = talk * 8.0 / (Math.Max(1, loud) * L / 48000.0) / 1000;
        // (the sound comes out one block late)
        return o.Skip(VoiceCodec.Block).ToArray();
    }

    /// <summary>Broken packets must not break anything: no exception, no endless loop, no sound without end.</summary>
    static void Junk()
    {
        var rng = new Random(7);
        var enc = new VoiceCodec.Encoder();
        var dec = new VoiceCodec.Decoder();
        var x = new float[VoiceCodec.PacketLen];
        var o = new float[VoiceCodec.PacketLen];
        float top = 0;
        int bad = 0;
        for (int i = 0; i < 40000; i++)
        {
            byte[] d;
            if (i % 2 == 0) rng.NextBytes(d = new byte[rng.Next(0, 1300)]);
            else
            {
                for (int k = 0; k < x.Length; k++) x[k] = (float)(rng.NextDouble() - 0.5) * (i % 5) * 0.4f;
                d = enc.Pack(x, 0, (ushort)i, false, false);
                for (int k = rng.Next(1, 6); k > 0; k--) d[rng.Next(d.Length)] = (byte)rng.Next(256);
                Array.Resize(ref d, rng.Next(4, d.Length));
            }
            if (!VoiceCodec.Decoder.Header(d, out _, out _, out _)) continue;
            dec.Unpack(d, o);
            foreach (float v in o)
            {
                if (float.IsNaN(v) || float.IsInfinity(v)) bad++;
                else top = Math.Max(top, Math.Abs(v));
            }
        }
        Console.WriteLine($"40000 broken packets: no crash, {bad} samples that are no number, loudest {top:0.0}");
    }

    static void Main(string[] a)
    {
        string dir = a[1];
        if (a[0] == "codec")
            foreach (var f in a.Skip(2))
            {
                var x = Load(Path.Combine(dir, f + ".wav"));
                var t = System.Diagnostics.Stopwatch.StartNew();
                var y = Through(x, 0, out double k, out int big, out double tk);
                double ms = t.Elapsed.TotalMilliseconds;
                double seg = 0; int n = 0;
                for (int at = 960; at + 960 < x.Length - 2048; at += 960)
                {
                    double s = 0, e = 0;
                    for (int i = 0; i < 960; i++) { double d = x[at + i] - y[at + i]; s += x[at + i] * x[at + i]; e += d * d; }
                    if (s / 960 < 1e-5) continue;
                    seg += 10 * Math.Log10(s / Math.Max(e, 1e-12)); n++;
                }
                Console.WriteLine($"{f,-8} {k,6:0.0} kbit/s, while talking {tk,6:0.0}, biggest packet {big} B, error {seg / n:0.0} dB below the sound, " +
                    $"{ms / (x.Length / 48000.0):0.0} ms work per second");
                Save(Path.Combine(dir, f + "_out.wav"), y);
                Save(Path.Combine(dir, f + "_loss.wav"), Through(x, 0.05, out _, out _, out _));
            }
        if (a[0] == "clean")
            foreach (var f in a.Skip(2))
            {
                var x = Load(Path.Combine(dir, f + ".wav"));
                var t = System.Diagnostics.Stopwatch.StartNew();
                foreach (var (even, name) in new[] { (false, "_clean"), (true, "_even") })
                {
                    var c = new VoiceClean { evenOut = even };
                    var o = new float[x.Length];
                    var part = new float[VoiceClean.Block];
                    int talk = 0;
                    for (int at = 0; at + part.Length <= x.Length; at += part.Length)
                    {
                        Array.Copy(x, at, part, 0, part.Length);
                        c.Run(part);
                        if (c.Speech) talk++;
                        Array.Copy(part, 0, o, at, part.Length);
                    }
                    Save(Path.Combine(dir, f + name + ".wav"), o);
                    Console.WriteLine($"{f + name,-22} speech in {100.0 * talk * part.Length / x.Length:0} % of the time, turned up by {c.Lift:0.0} dB at the end, " +
                        $"{t.Elapsed.TotalMilliseconds / (x.Length / 48000.0):0.0} ms work per second");
                }
            }
        if (a[0] == "junk") Junk();
#if VOICE_TRAIN
        if (a[0] == "train") Train(dir, a.Skip(2));
#endif
    }

#if VOICE_TRAIN
    static void Train(string dir, IEnumerable<string> files)
    {
        var count = new Dictionary<int[], long[]>();
        foreach (var k in VoiceTables.Mag) foreach (var c in k) count[c] = new long[VoiceTables.Escape + 1];
        foreach (var l in VoiceTables.Loud) count[l] = new long[VoiceTables.Jump * 2 + 1];
        VoiceTables.Count = (t, s) => count[t][s]++;
        foreach (var f in files)
        {
            // at three loudnesses: nobody sits equally close to the microphone
            foreach (float g in new[] { 1f, 0.35f, 0.12f }) Through(Load(Path.Combine(dir, f + ".wav")).Select(v => v * g).ToArray(), 0, out _, out _, out _);
        }
        const int All = 1 << VoiceTables.OddsBits;
        double bits = 0, fit = 0;
        Console.WriteLine("MAG zero, keep");
        for (int k = 0; k < VoiceTables.Kinds; k++)
        {
            var line = new List<string>();
            foreach (var c in VoiceTables.Mag[k])
            {
                var n = count[c]; double sum = n.Sum() + 1e-9, z = (n[0] + 0.5) / (sum + 1);
                double rest = sum - n[0], mean = 0;
                for (int s = 1; s < n.Length; s++) mean += (s - 1) * (double)n[s];
                double keep = rest < 1 ? 0.2 : mean / (mean + rest - n[VoiceTables.Escape]);
                foreach (var v in n) if (v > 0) bits -= v * Math.Log2(v / sum);
                for (int s = 0; s < n.Length; s++)
                {
                    double p = s == 0 ? z : (1 - z) * Math.Pow(keep, s - 1) * (s == VoiceTables.Escape ? 1 : 1 - keep);
                    if (n[s] > 0) fit -= n[s] * Math.Log2(Math.Max(p, 1.0 / All));
                }
                line.Add($"{{ {Math.Clamp((int)(z * All), 40, All - 60)}, {Math.Clamp((int)(keep * 1024), 20, 1000)} }}");
            }
            Console.WriteLine("            { " + string.Join(", ", line) + " },");
        }
        Console.WriteLine($"best possible {bits / 1e3:0} kbit, falling by a fixed share {fit / 1e3:0} kbit");
        foreach (var l in VoiceTables.Loud)
        {
            var n = count[l]; double sum = n.Sum();
            var o = n.Select(v => Math.Max(24, (int)(v / sum * All))).ToArray();
            o[VoiceTables.Jump] += All - o.Sum();
            Console.WriteLine("LOUD { " + string.Join(", ", o) + " }");
        }
    }
#endif
}

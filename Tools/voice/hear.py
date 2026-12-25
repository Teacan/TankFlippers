"""How much of the codec's error could be heard?  python Tools/voice/hear.py name ...   (name.wav against name_out.wav in Tools/out/voice)
A small model of the ear: the sound of every 21 ms is sorted into 1-Bark bands, a loud band covers its neighbours, and an error that stays
below that cover (and below the quietest sound one can hear at a loud listening level) is silent. Prints how far the error is under the cover."""
import os, sys
import numpy as np
from scipy.io import wavfile
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../out/voice")
N = 1024
f = np.fft.rfftfreq(N, 1 / 48000)
bark = 13 * np.arctan(0.00076 * f) + 3.5 * np.arctan((f / 7500) ** 2)
B = np.where(f > 15900, 99, np.minimum(bark.astype(int), 23))      # (nothing above 16 kHz is sent)
sel = np.stack([B == b for b in range(24)]).astype(float)
c = np.arange(24) + 0.5
d = c[:, None] - c[None, :]                                      # masked band minus masking band
spread = 10 ** (np.where(d >= 0, -10 * d, 27 * d) / 10)          # -10 dB per Bark upwards, -27 downwards
# what a cover has to be louder than: hums (the low half of speech) 14.5 dB + 1 per Bark, hisses (the high half) 6 to 9 dB
hum = np.clip((16 - c) / 6, 0, 1)
offset = 10 ** (-(hum * (14.5 + c) + (1 - hum) * 8) / 10)
fc = np.array([f[B == b].mean() for b in range(24)]) / 1000
quiet = 3.64 * fc ** -0.8 - 6.5 * np.exp(-0.6 * (fc - 3.3) ** 2) + 1e-3 * fc ** 4   # dB SPL; full scale = 100 dB
for n in [a for a in sys.argv[1:] if a[0] != '-']:
    x, y = [wavfile.read(os.path.join(D, n + e + ".wav"))[1].astype(float) / 32768 for e in ("", "_out")]
    m = min(len(x), len(y)) - 2048
    x, y = x[:m], y[:m]
    w = np.hanning(N)
    I = np.arange(0, m - N, N // 2)[:, None] + np.arange(N)
    X, E = [np.abs(np.fft.rfft(s[I] * w, axis=1)) ** 2 * (4 / (w.sum() ** 2)) for s in (x, y - x)]
    X, E = X @ sel.T, E @ sel.T
    cover = np.maximum((X @ spread.T) * offset, 10 ** ((quiet - 100) / 10))
    r = 10 * np.log10(E / cover + 1e-9)
    talk = X.sum(1) > 1e-6
    r = r[talk]
    print(f"{n:8} error under the cover by {-np.median(r):5.1f} dB (median), worst band of a moment {-np.median(r.max(1)):5.1f} dB, "
          f"moments with something above it {100 * (r.max(1) > 0).mean():4.1f} %, by more than 3 dB {100 * (r.max(1) > 3).mean():4.1f} %")
    if "-v" in sys.argv: print("   per band:", " ".join(f"{v:.0f}" for v in np.median(r, axis=0)))

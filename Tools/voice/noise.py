"""Noise suppression, judged:  python Tools/voice/noise.py make|judge [sp1|low0]   (needs the samples; between the two: bench.sh clean <names it prints>)"""
import os, sys
import numpy as np
from scipy.io import wavfile
from scipy.ndimage import uniform_filter1d
from scipy.signal import lfilter, stft
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../out/voice")
SR = 48000
rng = np.random.default_rng(1)
rd = lambda n: wavfile.read(os.path.join(D, n + ".wav"))[1].astype(float) / 32768
wr = lambda n, x: wavfile.write(os.path.join(D, n + ".wav"), SR, np.round(np.clip(x, -1, 1) * 32767).astype("<i2"))


def rooms(n):
    w = rng.standard_normal(n)
    t = np.arange(n) / SR
    fan = lfilter([1], [1, -0.985], w)
    hum = sum(np.sin(2 * np.pi * 50 * k * t) / k for k in (1, 2, 3, 4, 6, 8)) + 0.15 * rng.standard_normal(n)
    return {"fan": fan / fan.std(), "hiss": w, "hum": hum / hum.std()}


names = []
for v in sys.argv[2:] or ("sp1", "low0"):
    x = np.r_[np.zeros(SR), rd(v), np.zeros(SR)]
    act = uniform_filter1d(x ** 2, 960) > 1e-4
    lvl = np.sqrt((x[act] ** 2).mean())
    for room, noise in rooms(len(x)).items():
        for db in (15, 25):
            n = f"{v}_{room}{db}"
            names.append(n)
            y = noise * lvl * 10 ** (-db / 20)
            if sys.argv[1] == "make":
                wr(n, x + y)
                continue
            z, d = rd(n + "_clean"), 512 + 256
            z = np.r_[z[d:], np.zeros(d)]
            pause = uniform_filter1d(act.astype(float), SR // 2) < 1e-6
            pause[:SR // 2] = False
            down = 10 * np.log10((y[pause] ** 2).mean() / (z[pause] ** 2).mean())
            f, _, X = stft(x, SR, nperseg=1024)
            f, _, Z = stft(z, SR, nperseg=1024)
            f, _, Y = stft(x + y, SR, nperseg=1024)
            loud = (np.abs(X) ** 2).sum(0) > np.percentile((np.abs(X) ** 2).sum(0), 60)
            top = np.abs(X) > np.abs(X)[:, loud].max(0).mean() * 0.03
            m = top & loud[None, :]
            loss = 20 * np.log10(np.abs(Z[m]).mean() / np.abs(X[m]).mean())
            hi = m & (f[:, None] > 3500)
            crisp = 20 * np.log10(np.abs(Z[hi]).mean() / np.abs(X[hi]).mean()) if hi.any() else 0
            wob = lambda S: (lambda q: (q ** 2).mean() / q.mean() ** 2)(np.abs(S[5:300][:, ~loud & np.interp(np.arange(S.shape[1]) * 512, np.arange(len(x)), pause.astype(float)).astype(bool)]) ** 2)
            print(f"{n:12} noise in pauses down by {down:4.1f} dB, the voice itself {loss:+.1f} dB, its highs {crisp:+.1f} dB, chirping {wob(Z) / wob(Y):.2f} (1 = as even as before)")
if sys.argv[1] == "make":
    print(" ".join(names))

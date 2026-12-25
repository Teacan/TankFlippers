"""No noise at all: does the cleaning leave a clean voice alone?  python Tools/voice/alone.py name ...   (after bench.sh clean name ...)"""
import os, sys
import numpy as np
from scipy.io import wavfile
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../out/voice")
for n in sys.argv[1:]:
    x, z = [wavfile.read(os.path.join(D, n + e + ".wav"))[1].astype(float) / 32768 for e in ("", "_clean")]
    d = 512 + 256                       # (one block of the transform, 5 ms of the limiter's look ahead)
    m = len(x) - 2100
    w = np.hanning(1024)
    I = np.arange(0, m - 1024, 512)[:, None] + np.arange(1024)
    X, Z = [np.abs(np.fft.rfft(s[I] * w, axis=1)) for s in (x[:m], z[d:d + m])]
    loud = X > X.max() * 10 ** (-45 / 20)
    loud[:, :4] = False                 # (below 190 Hz the rumble filter is allowed to work)
    db = 20 * np.log10(Z[loud] / X[loud])
    print(f"{n:8} comes {d / 48:.0f} ms later; its tones: {np.median(db):+.2f} dB in the middle, 9 of 10 between {np.percentile(db, 5):+.1f} and {np.percentile(db, 95):+.1f} dB")

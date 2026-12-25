"""The voices of the townspeople: a language nobody speaks, said by voices that sound like people.

    python Tools/voice/people.py            all of them  ->  Assets/TankFlippers/Resources/Talk/<name>.ogg + talk.txt
    python Tools/voice/people.py edna chef  only these (talk.txt keeps the others)
    python Tools/voice/people.py -check     length, loudness, pitch and pauses of what is there

A speech model (Kokoro 82M, Apache 2.0) reads made-up words written in phonetic letters. Every person has a voice of their own (one of the
model's or a mix of two), a size, a tempo and a temper, and their own two dozen sentences. The game only gets the finished recordings: the
model (kokoro-v1.0.onnx, voices-v1.0.bin from github.com/thewh1teagle/kokoro-onnx, config.json from huggingface.co/hexgrad/Kokoro-82M)
lies in Tools/out/tts/model, onnxruntime in Tools/out/tts/py; both are not part of the repo."""
import json, os, random, subprocess, sys
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(HERE + "/../..")
TTS = ROOT + "/Tools/out/tts"
OUT = ROOT + "/Assets/TankFlippers/Resources/Talk"
sys.path.insert(0, TTS + "/py")
import numpy as np
from scipy.signal import butter, fftconvolve, medfilt, sosfiltfilt

SR = 24000
FRAME = 600          # samples per step of the model's clock
LIP = 0.04           # seconds per letter in the table of the lips

# ---------------------------------------------------------------- who sounds like what
# voice (or two, mixed half and half), size of the voice (1 = as recorded, less = bigger body), tempo, how much the tune goes up and down,
# quaver of an old throat, echo of a big empty place, cloth in front of the mouth
def P(voice, size=1.0, tempo=1.0, tune=1.2, old=0.0, echo=0.0, mask=0.0):
    return dict(voice=voice.split("+"), size=size, tempo=tempo, tune=tune, old=old, echo=echo, mask=mask)

PEOPLE = {
    # the ones with a name, in the order of Crowd.cast
    "edna": P("bf_emma+bf_alice", 1.10, 0.92, 1.45, old=0.016),
    "student": P("am_echo", 0.98, 0.86, 0.85),
    "dentist": P("am_puck", 1.10, 1.05, 1.25),
    "mum": P("af_sarah", 1.0, 1.06, 1.15),
    "chef": P("im_nicola", 1.28, 1.04, 1.5),
    "lady": P("bf_isabella", 1.05, 0.93, 1.5),
    "kraken": P("bm_fable", 1.16, 1.02, 1.5),
    "farmer": P("af_bella", 0.90, 1.0, 1.3),
    "curator": P("ff_siwis", 0.94, 0.94, 1.2),
    "keeper": P("bm_lewis+am_onyx", 1.0, 0.84, 1.15, echo=0.22),
    "shark": P("am_onyx", 0.93, 0.96, 1.3),
    "dave": P("am_fenrir", 0.83, 0.95, 1.2),
    "tanaka": P("jm_kumo", 1.14, 0.9, 1.35, old=0.013),
    "ranger": P("am_michael", 0.93, 0.98, 1.2),
    "police": P("am_adam", 0.94, 1.0, 1.25),
    "butler": P("bm_george", 0.93, 0.9, 1.0),
    "baroness": P("ef_dora+pf_dora", 0.96, 0.84, 1.55),
    "moss": P("hm_omega", 0.86, 0.87, 1.15),
    "director": P("af_kore", 1.10, 1.08, 1.05),
    "marina": P("af_jessica", 1.10, 1.1, 1.3),
    "sparky": P("am_eric", 1.20, 1.16, 1.4),
    "volta": P("af_sky", 1.06, 0.92, 0.95),
    "crystal": P("bf_lily", 1.10, 0.95, 1.3),
    "bruno": P("zm_yunjian", 0.78, 0.96, 1.2),
    "juno": P("af_aoede", 1.14, 1.1, 1.3),
    "desk": P("af_alloy", 1.20, 1.0, 1.45),
    "nurse": P("hf_beta", 0.96, 0.96, 1.05, mask=0.6),
    # everybody else: by age and build, several of each
    "man1": P("am_liam", 1.0, 1.04, 1.15),
    "man2": P("em_alex", 0.96, 1.0, 1.25),
    "man3": P("bm_daniel", 1.0, 1.0, 1.2),
    "man4": P("zm_yunxi", 0.88, 1.02, 1.2),
    "man5": P("hm_psi", 0.92, 0.98, 1.1),
    "big1": P("zm_yunyang", 0.82, 0.94, 1.2),
    "big2": P("pm_alex", 0.80, 0.95, 1.3),
    "lad": P("am_puck+am_eric", 1.10, 1.08, 1.0),
    "woman1": P("af_heart", 1.0, 1.02, 1.15),
    "woman2": P("if_sara", 0.97, 1.05, 1.3),
    "woman3": P("hf_alpha", 1.0, 1.0, 1.2),
    "woman4": P("af_river", 1.08, 1.05, 1.15),
    "woman5": P("af_nova", 1.12, 1.0, 1.25),
    "woman6": P("zf_xiaoxiao", 0.9, 1.0, 1.1),
    "granny1": P("bf_alice", 0.98, 0.88, 1.35, old=0.018),
    "granny2": P("af_bella+jf_gongitsune", 0.97, 0.9, 1.3, old=0.02),
    "grandpa1": P("am_santa", 0.80, 0.88, 1.25, old=0.016),
    "grandpa2": P("pm_santa", 0.86, 0.9, 1.25, old=0.014),
    "kid1": P("zm_yunxia", 1.08, 1.1, 1.35),
    "kid2": P("zf_xiaoyi", 1.10, 1.1, 1.35),
    "toddler": P("zf_xiaoyi+zm_yunxia", 1.38, 0.95, 1.5),
}

# ---------------------------------------------------------------- the language
# (phonetic letters as the model knows them: A = ay, I = eye, O = oh, W = ow, Y = oy; the mark stands in front of the stressed vowel)
NOUNS = ("bəlˈupi nˈɑdəɹ wˈɪmbəl fɹədˈuni flˈʌbə ʃˈumi ɡɹˈumbəl tˈɪldi nˈupəl wˈɑmpə dɹˈulə fɹˈɔbəl kwˈɪbə pˈɑʧi snˈObi mɪɡˈɑlu plˈOmən fˈulənd "
         "ɡəlˈɔmi jˈʌbəl lˈɑmbi zˈupəɹ pəmˈOli kɹˈʌnfi skwˈɑbi bˈYnə fwˈɪpi nˈɛblɪn ʤˈɑmbəl ʤˈuni mˈʌʤi wˈudəl hˈʌmpəl ɹˈunɪk sˈɔmpi vˈɛmpəɹ vɪlˈunə "
         "klˈɑmfi ɡlˈudəl ɡlˈɪmpə kˈɑbəʃ ɹəmbˈudi sləbˈænə tɪkəlˈOni flɪbənˈɑdəɹ ʃəbˈɑmbə dɪdəlˈum hˈɔbənɑk mˈɪɡəlʌf tɹˈɑndəl").split()
VERBS = "blˈun hˈæmɪ snˈɪb ɡlˈʌmp wˈɪb flˈɔŋk dɹˈɪb mˈʌnʧ kwˈɔ plˈɪŋk nˈum bɹˈɪb smˈul tɹˈIp fˈæm lˈWp".split()
SMALL = "nə fə sə də lə mi bɪ ɪn wɛ jə tə ʌm".split()
STARTS = "ˈO ˈɑ nˈA jˈA bˈɑ ˈulə hˈɛ wˈɛl nˈu".split()
HUMS = "mˈmm. hˈʌ? ˈɑhɑ. ˈOjojO. mhˈm. hˈm. pˈɑpəpɑ. ˈuhu.".split()
CROSS = "hˈA! fˈɪlpəʃ! ɡɹˈɑtsɪk! blˈɔtəɹ! kɹˈʌtsək! hˈɔpla! tɹˈæbək! ʃnˈɑtəɹ!".split()

def words(r, n):
    """n words in a row that sound like somebody means something: small ones between the big ones."""
    o = []
    for i in range(n):
        if o and o[-1] in SMALL: o.append(r.choice(NOUNS))
        elif i == n - 1: o.append(r.choice(NOUNS + VERBS))
        else: o.append(r.choice(SMALL if i and r.random() < 0.55 else NOUNS if r.random() < 0.7 else VERBS))
    return o

def sentence(r, n, end):
    w = words(r, n)
    if n >= 6: w[n // 2] += ","
    if r.random() < 0.3 and n >= 3: w[0] = r.choice(STARTS) + ","
    return " ".join(w) + end

def script(name):
    """What one person has to say: (mood, sentence). s = says, q = asks, e = is delighted, a = is furious, o = is hurt, h = hums."""
    r = random.Random("tank" + name)
    calm = [("s", sentence(r, n, ".")) for n in (4, 2, 6, 3, 8, 5, 10)]
    lively = [("q", sentence(r, 4, "?")), ("e", sentence(r, 3, "!")), ("q", sentence(r, 2, "?")), ("e", sentence(r, 6, "!")),
              ("q", sentence(r, 7, "?")), ("e", sentence(r, 2, "!"))]
    a, b, c = r.sample(CROSS[1:], 3)
    cross = [("a", "hˈA! " + a), ("a", b + " " + sentence(r, 4, "!")), ("a", c + " " + r.choice(NOUNS) + "!")]
    hurt = [("o", "ˈɑːː! ˈW, ˈW, ˈW! " + sentence(r, 2, "!")), ("o", "ˈWː!"), ("o", "ˈuːː, ˈIjɑjˈIː!")]
    hum = [("h", h) for h in r.sample(HUMS, 3)]
    return [calm, lively, cross + hum, hurt + [("s", sentence(r, 5, "."))]]

# ---------------------------------------------------------------- the model
_model = None
def model():
    global _model
    if _model is None:
        import onnxruntime as o
        so = o.SessionOptions()
        so.intra_op_num_threads = 1
        _model = (o.InferenceSession(TTS + "/model/kokoro-v1.0.onnx", so, providers=["CPUExecutionProvider"]), np.load(TTS + "/model/voices-v1.0.bin"),
                  json.load(open(TTS + "/model/config.json", encoding="utf-8"))["vocab"])
    return _model

def read(p, text, speed):
    """The sound of a text, and for every letter where it ends (samples)."""
    s, voices, vocab = model()
    miss = {c for c in text if c not in vocab}
    if miss: raise SystemExit(f"letters the model doesn't know: {miss}")
    ids = [vocab[c] for c in text]
    style = np.mean([voices[v][len(ids)] for v in p["voice"]], axis=0).astype(np.float32)
    w, d = s.run(None, {"input_ids": np.array([[0] + ids + [0]], dtype=np.int64), "style": style, "speed": np.array([speed], dtype=np.float32)})
    return np.asarray(w).ravel().astype(np.float64), np.cumsum(np.asarray(d).ravel())[:-1] * FRAME

# ---------------------------------------------------------------- pitch
def tune_of(w, hop=240, win=1200):
    """Pitch (Hz, 0 = none) every 10 ms, and the loudness."""
    n = max(1, (len(w) - win) // hop + 1)
    w = np.pad(w, (0, win))
    h = np.hanning(win)
    own = np.fft.irfft(abs(np.fft.rfft(h, 4096)) ** 2)[:win]
    a, b = SR // 520, SR // 60
    s = np.lib.stride_tricks.sliding_window_view(w, win)[: n * hop : hop][:n] * h
    e = np.sqrt((s * s).mean(1))
    r = np.fft.irfft(abs(np.fft.rfft(s, 4096, axis=1)) ** 2, axis=1)[:, :win]
    r = r / (r[:, :1] + 1e-9) / (own / own[0] + 1e-3)
    k = a + np.argmax(r[:, a:b] * (1 - 0.12 * np.arange(b - a) / (b - a)), axis=1)
    f = np.where(r[np.arange(n), k] > 0.6, SR / k, 0.0)
    f[e < e.max() * 0.06] = 0
    return f, e

def bend(w, p, mood, hop=240):
    """Plays the recording faster and slower, like a finger on a record: more tune, a rise at the end of a question, an old throat's quaver.
    Nothing is taken apart and glued together, so nothing can sound like a machine."""
    f, e = tune_of(w, hop)
    n = len(f)
    rate = np.full(n, p["size"] * {"a": 1.07, "e": 1.03, "o": 1.12}.get(mood, 1.0))
    on = f > 0
    if on.sum() > 5:
        mid = np.median(f[on])
        dev = np.interp(np.arange(n), np.flatnonzero(on), np.log(f[on] / mid))
        # (without the jumps where the measuring was an octave off)
        dev = np.clip(medfilt(np.pad(dev, 6, "edge"), 13)[6:-6], -0.5, 0.5)
        k = np.hanning(23)
        dev = np.convolve(np.pad(dev, 11, "edge"), k / k.sum(), "valid")
        more = p["tune"] - 1 + {"e": 0.15, "a": 0.2, "o": 0.3}.get(mood, 0.0)
        rate *= np.exp(np.clip(dev * more, -0.22, 0.22))
    t = np.arange(n) * hop / SR
    end = t[np.flatnonzero(e > e.max() * 0.1)[-1]]
    if mood == "q": rate *= 1 + 0.16 * np.clip((t - end + 0.32) / 0.32, 0, 1) ** 1.5
    if mood == "o": rate *= 1.08 - 0.2 * np.clip(t / max(end, 0.1), 0, 1)
    if p["old"] > 0: rate *= 1 + p["old"] * np.sin(2 * np.pi * 5.3 * t) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.7 * t))
    r = np.interp(np.arange(len(w)), np.arange(n) * hop + 600, rate)
    # where in the recording each new sample comes from
    clock = np.concatenate(([0.0], np.cumsum(1.0 / r)))          # new time of every old sample
    m = int(clock[-1])
    src = np.interp(np.arange(m), clock, np.arange(len(clock)))
    return sinc(w, src, float(rate.max()))

def sinc(w, src, fastest, half=16):
    """Reads between the samples (windowed sinc), with the top cut off where playing it faster would fold it back."""
    if fastest > 1.0:
        sos = butter(6, min(0.98, 0.96 / fastest), output="sos")
        w = sosfiltfilt(sos, w)
    pad = np.pad(w, half + 1)
    i = np.floor(src).astype(int)
    fr = src - i
    o = np.zeros(len(src))
    for k in range(-half + 1, half + 1):
        x = fr - k
        o += pad[i + k + half + 1] * np.sinc(x) * (0.5 + 0.5 * np.cos(np.pi * np.clip(x / half, -1, 1)))
    return o

# ---------------------------------------------------------------- finishing
def trim(w):
    """Without the silence round it, soft at both ends."""
    hop = 120
    e = np.sqrt(np.convolve(w * w, np.ones(hop * 2) / (hop * 2), "same"))
    on = np.flatnonzero(e > e.max() * 0.012)
    a, b = max(0, on[0] - 240), min(len(w), on[-1] + 720)
    w = w[a:b].copy()
    i, o = min(120, len(w) // 4), min(720, len(w) // 4)
    w[:i] *= np.linspace(0, 1, i)
    w[-o:] *= np.linspace(1, 0, o) ** 1.5
    return w

def finish(w, p, mood):
    w = sosfiltfilt(butter(2, 70 / (SR / 2), "high", output="sos"), w)
    if p["mask"] > 0: w = w * (1 - p["mask"]) + sosfiltfilt(butter(1, 2200 / (SR / 2), output="sos"), w) * p["mask"] * 1.15
    if p["echo"] > 0:
        r = np.random.default_rng(3)
        n = int(0.7 * SR)
        room = r.standard_normal(n) * np.exp(-np.arange(n) / SR * 7.5)
        room[: int(0.012 * SR)] = 0
        room = sosfiltfilt(butter(2, [250 / (SR / 2), 3000 / (SR / 2)], "band", output="sos"), room)
        room /= np.sqrt((room ** 2).sum())
        wet = fftconvolve(w, room)
        w = np.pad(w, (0, len(wet) - len(w))) + wet * p["echo"]
    w = trim(w)
    # the same loudness for everybody: measured where somebody speaks
    e = np.sqrt(np.convolve(w * w, np.ones(960) / 960, "same"))
    loud = np.sqrt((e[e > e.max() * 0.15] ** 2).mean())
    w = w / loud * 10 ** (({"a": -15.5, "e": -17.5, "o": -16.5, "h": -20.5}.get(mood, -18.5)) / 20)
    top = 0.6
    over = abs(w) > top
    w[over] = np.sign(w[over]) * (top + (0.92 - top) * np.tanh((abs(w[over]) - top) / (0.92 - top)))
    return w

def lips(w):
    """How far the mouth is open, one letter per 0.04 s: 0 shut .. f wide."""
    n = int(LIP * SR)
    k = -(-len(w) // n)
    e = np.array([np.sqrt((w[i * n:(i + 1) * n] ** 2).mean()) for i in range(k)])
    q = np.clip((e / (np.percentile(e, 92) + 1e-6)) ** 0.8, 0, 1)
    return "".join("0123456789abcdef"[int(round(x * 15))] for x in q)

def record(name):
    p = PEOPLE[name]
    out, rows, at = [np.zeros(int(0.1 * SR))], [], 0.1
    for part in script(name):
        text = " ".join(s for _, s in part)
        speed = {"a": 1.06}.get(part[0][0], 1.0) * p["tempo"] / p["size"]
        w, ends = read(p, text, speed)
        k, pieces = 0, []
        for mood, s in part:
            a, b = k, k + len(s)
            k = b + 1
            pieces.append((mood, a, b))
        for i, (mood, a, b) in enumerate(pieces):
            # from the middle of the pause before to the middle of the pause after: where it is most quiet
            lo = 0 if i == 0 else quiet(w, ends, a)
            hi = len(w) if i == len(pieces) - 1 else quiet(w, ends, pieces[i + 1][1])
            c = finish(bend(trim(w[lo:hi]), p, mood), p, mood)
            if mood in "he" and len(s) < 24 and ((tune_of(c)[0] > 0).mean() < 0.2 or len(c) < 0.19 * SR): continue   # (more breath than voice)
            rows.append((mood, at, len(c) / SR, lips(c)))
            gap = np.zeros(int(0.16 * SR))
            out += [c, gap]
            at += (len(c) + len(gap)) / SR
    return name, np.concatenate(out), rows

def quiet(w, ends, first):
    """The most quiet spot round the space in front of letter number `first`."""
    # ends[0] = the silence before the text, ends[k + 1] = letter k
    a, b = int(ends[max(0, first - 2)]), int(ends[min(len(ends) - 1, first)] + FRAME * 2)
    e = np.convolve(w[a:b] ** 2, np.ones(480) / 480, "same")
    return a + int(np.argmin(e[240:-240])) + 240

def quietly():
    """Whoever sits at this PC goes first."""
    if os.name == "nt":
        import ctypes
        k = ctypes.windll.kernel32
        k.SetPriorityClass(ctypes.c_void_p(k.GetCurrentProcess()), 0x4000)

def table():
    t = {}
    f = OUT + "/talk.txt"
    if os.path.exists(f):
        for l in open(f, encoding="ascii"):
            c = l.split()
            if len(c) == 1: t[c[0]] = []; who = c[0]
            elif c: t[who].append((c[0], int(c[1]) / 1000, int(c[2]) / 1000, c[3]))
    return t

def main(names):
    os.makedirs(OUT, exist_ok=True)
    t = table()
    with ProcessPoolExecutor(min(9, len(names)), initializer=quietly) as ex:
        for name, w, rows in ex.map(record, names):
            pcm = (np.clip(w, -1, 1) * 32767).astype("<i2").tobytes()
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "s16le", "-ar", str(SR), "-ac", "1", "-i", "-", "-map_metadata", "-1", "-c:a",
                            "libvorbis", "-q:a", "5", f"{OUT}/{name}.ogg"], input=pcm, check=True)
            t[name] = rows
            print(f"{name:9s} {len(w) / SR:5.1f} s  {len(rows)} pieces", flush=True)
    with open(OUT + "/talk.txt", "w", encoding="ascii", newline="\n") as f:
        for name in PEOPLE:
            if name not in t: continue
            f.write(name + "\n")
            for m, a, l, lip in t[name]: f.write(f"{m} {round(a * 1000)} {round(l * 1000)} {lip}\n")

def load(name):
    raw = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", f"{OUT}/{name}.ogg", "-f", "s16le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<i2") / 32768.0

def listen(who):
    """One line of numbers about one person."""
    name, rows = who
    w = load(name)
    pitch, notes = [], []
    for i, (m, a, l, lip) in enumerate(rows):
        c = w[int(a * SR):int((a + l) * SR)]
        f, e = tune_of(c)
        v = f[f > 0]
        if len(v): pitch.append(np.median(v))
        hole = max((len(x) for x in "".join("." if ch in "01" else "#" for ch in lip).split("#")), default=0) * LIP
        if len(v) / max(1, len(f)) < 0.2: notes.append(f"{i}{m} little voice {len(v) / len(f):.2f}")
        if hole > 0.45: notes.append(f"{i}{m} hole {hole:.2f} s")
        if l < 0.18 or l > 6.5: notes.append(f"{i}{m} {l:.2f} s long")
        if max(abs(c[:20])) > 0.03 or max(abs(c[-20:])) > 0.03: notes.append(f"{i}{m} click")
    ls = [l for m, _, l, _ in rows]
    print(f"{name:9s} {len(w) / SR:5.1f} s  {len(rows)} pieces {min(ls):.2f}-{max(ls):.2f} s  {np.median(pitch):4.0f} Hz  peak {abs(w).max():.2f}  {'; '.join(notes)}", flush=True)
    return len(notes), len(w) / SR, os.path.getsize(f"{OUT}/{name}.ogg")

def check():
    """Numbers for what ears would notice: too long or short, a hole or a click, no voice in it."""
    with ProcessPoolExecutor(6, initializer=quietly) as ex: r = np.array(list(ex.map(listen, table().items())))
    print(f"{r[:, 1].sum():.0f} s, {r[:, 2].sum() / 1e6:.1f} MB, doubtful {r[:, 0].sum():.0f}")

if __name__ == "__main__":
    a = sys.argv[1:]
    if a == ["-check"]: check()
    else: main(a or list(PEOPLE))

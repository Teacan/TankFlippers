"""The paintings: the great masters, retold with fish. Every function gives a picture as an array, twice as big as it ends up in the game."""
from paint import *

OIL = dict(sizes=(24, 12, 6, 2.8))


def portrait(name, bg, seed, y=0.5, h=1.0, x=0.5, W=896, H=1120, old=0.4, cracks=0.3, **k):
    a = lay(bg(H, W), cut(name), x, y, h=h)
    return varnish(oil(a, seed, **{**OIL, **k}), old, seed, cracks)


def dusk(c0, c1, glow=None, at=(0.35, 0.35), seed=1):
    def f(H, W):
        x, y = grid(H, W)
        a = ramp(H, W, [(0, c0), (1, c1)])
        if glow:
            a = mix(a, glow, 0.62 * np.exp(-((x - at[0]) ** 2 + (y - at[1]) ** 2) / 0.10) + 0.10 * noise(H, W, 180, seed))
        return a
    return f


def hills(H, W, seed, horizon, cols, rough=0.06, sky=None):
    """A landscape far away: layers of hills, each a little nearer."""
    a = sky if sky is not None else ramp(H, W, [(0, "#8aa0a8"), (horizon, "#d8cfa4"), (1, "#d8cfa4")])
    x, y = grid(H, W)
    for i, c in enumerate(cols):
        l = horizon + 0.10 * i + rough * (1 + 0.6 * i) * noise(1, W, 200 / (1 + 0.3 * i), seed + i, 4)[0]
        k = step(-0.003, 0.003, y - l[None, :])
        shade = 1 + 0.16 * noise(H, W, 50, seed + 20 + i, 3)
        a = a * (1 - k[..., None]) + (hexc(c) * shade[..., None]) * k[..., None]
    return a


def barnaby():
    return portrait("barnaby", dusk("#5a4630", "#2a1e14", "#a8804c"), 2, 0.52, 0.96, H=1152, W=922, sizes=(24, 12, 6, 2.6))


def pearl():
    return portrait("pearl", dusk("#12181a", "#0c1012", "#2a3430"), 1, cracks=0.4)


def mona():
    def bg(H, W):
        a = hills(H, W, 5, 0.34, ["#8a9a84", "#77825e", "#6a6a44", "#574c2e"], 0.05)
        x, y = grid(H, W)
        r = np.abs(x - 0.16 - 0.07 * np.sin(y * 16)) < 0.012 + 0.05 * np.clip(y - 0.42, 0, 1)
        return mix(a, "#b8b488", (r & (y > 0.42) & (y < 0.8)) * 0.8)
    return portrait("mona", bg, 4, old=0.75, cracks=0.45)


def admiral():
    def bg(H, W):
        a = ramp(H, W, [(0, "#3a4658"), (0.55, "#b0886a"), (0.7, "#5a5a60"), (1, "#2a3038")])
        a = mix(a, "#e8c08a", 0.35 * step(0, 1.2, noise(H, W, 220, 3, 4, (0.5, 1.6))))
        return lay(a, tone(cut("o_PirateShip", True), 0.7, 0.45), 0.86, 0.56, w=0.26)
    return portrait("admiral", bg, 6, cracks=0.35)


def swirls(H, W, cs):
    """A field of angles that curls round the points cs = [(x, y, radius)…]."""
    x, y = grid(H, W)
    y = y * H / W
    u, v = np.full((H, W), 1.0), 0.25 * np.sin(x * 9)
    for cx, cy, r in cs:
        dx, dy = x - cx, y - cy * H / W
        d = np.hypot(dx, dy) + 1e-6
        k = np.exp(-(d / r) ** 2) * 6
        u, v = u - dy / d * k, v + dx / d * k
    return np.arctan2(v, u)


def vincent():
    H, W = 1120, 896
    cs = [(0.2, 0.2, 0.22), (0.78, 0.15, 0.2), (0.12, 0.6, 0.16), (0.9, 0.52, 0.18), (0.5, 0.06, 0.12)]
    f = swirls(H, W, cs)
    a = np.tile(hexc("#4a98a0"), (H, W, 1))
    a = mix(a, "#2a6a8a", 0.5 + 0.5 * np.sin(noise(H, W, 90, 3) * 5 + f * 2))
    a = mix(a, "#a8d8c0", 0.35 * step(0.3, 1.2, noise(H, W, 60, 8)))
    a = lay(a, cut("vincent"), 0.5, 0.5, h=1.0)
    m = np.asarray(cut("vincent").resize((W, H)).getchannel("A"), float) / 255
    return oil(a, 7, sizes=(20, 13, 7, 3.4), length=11, way=f, wayk=0.0, jitter=0.10, relief=0.8) * 1.0 + 0 * m[..., None]


def scream():
    H, W = 1120, 896
    x, y = grid(H, W)
    w = 0.035 * np.sin(x * 7 + 1) + 0.02 * np.sin(x * 15)
    a = ramp(H, W, [(0, "#d8542a"), (0.18, "#f09a3a"), (0.30, "#e8602c"), (0.42, "#f0b050"), (0.5, "#3a5a7a"), (0.75, "#20405a"), (1, "#283848")])
    yy = np.clip(((y + w) * H).astype(int), 0, H - 1)
    a = np.take_along_axis(a, yy[..., None].repeat(3, -1), 0)
    a = mix(a, "#f8d080", 0.5 * step(0.4, 0.9, np.sin((y + w) * 60)) * step(0.45, 0.4, y))
    a = mix(a, "#88a8a0", 0.45 * step(0.5, 0.95, np.sin((y + w * 2) * 48 + x * 4)) * step(0.48, 0.55, y))
    br = y > 0.98 - 0.42 * x[:, ::-1] * 0 - 0.62 * (1 - x) + 0.02  # the bridge comes in from the left
    a = mix(a, "#7a5030", br * 1.0)
    a = mix(a, "#4a2c1c", br * step(0.3, 0.1, np.abs(((y - 0.62 * x) * 14) % 1 - 0.5)) * 0.8)
    for o in (0.0, 0.10):
        l = 0.36 + o + 0.62 * x
        a = mix(a, "#5a3620", (np.abs(y - l) < 0.014) * 1.0)
    for px in (0.06, 0.22, 0.40):
        a = mix(a, "#5a3620", ((np.abs(x - px) < 0.010) & (y > 0.36 + 0.62 * x)) * 1.0)
    a = lay(a, cut("c_SirReginaldGillsworthIII", True), 0.10, 0.36, w=0.10)
    a = lay(a, cut("scream"), 0.55, 0.56, h=0.92)
    f = np.arctan2(0.25 * np.cos(x * 7 + 1) + 0.3 * np.cos(x * 15), 1)
    return oil(a, 9, sizes=(22, 14, 7, 3.4), length=13, way=f, wayk=0.0, jitter=0.10, relief=0.7, ground="#a85a2a")


def gothic():
    def bg(H, W):
        a = ramp(H, W, [(0, "#a8c4d0"), (0.4, "#dce4dc"), (1, "#dce4dc")])
        im = img(a)
        d = ImageDraw.Draw(im)
        def P(*q):
            return [(int(x * W), int(y * H)) for x, y in q]
        for cx, r in ((0.05, 0.16), (0.2, 0.12), (0.92, 0.15), (0.8, 0.10)):
            d.ellipse([int((cx - r) * W), int(0.22 * H), int((cx + r) * W), int(0.50 * H)], rgb("#6a8a4a"))
        d.polygon(P((0.16, 0.34), (0.5, 0.02), (0.86, 0.34)), rgb("#6a5a50"))
        d.polygon(P((0.20, 0.36), (0.5, 0.07), (0.82, 0.36), (0.82, 0.7), (0.20, 0.7)), rgb("#efeade"))
        for i in range(24):
            x0 = 0.2 + 0.026 * i
            d.line(P((x0, 0.1), (x0, 0.7)), rgb("#d4ccba"), 3)
        d.polygon(P((0.0, 0.02), (0.5, -0.4), (0.5, 0.02)), rgb("#a8c4d0"))
        d.pieslice([int(0.41 * W), int(0.13 * H), int(0.59 * W), int(0.32 * H)], 180, 360, rgb("#54443c"))
        d.rectangle([int(0.41 * W), int(0.222 * H), int(0.59 * W), int(0.34 * H)], rgb("#54443c"))
        d.pieslice([int(0.425 * W), int(0.143 * H), int(0.575 * W), int(0.31 * H)], 180, 360, rgb("#8ac0d0"))
        d.rectangle([int(0.425 * W), int(0.224 * H), int(0.575 * W), int(0.33 * H)], rgb("#8ac0d0"))
        d.line(P((0.5, 0.143), (0.5, 0.33)), rgb("#54443c"), 8)
        d.line(P((0.425, 0.24), (0.575, 0.24)), rgb("#54443c"), 7)
        b = arr(im)
        keep = arr(img(a))
        x, y = grid(H, W)
        out = (y < 0.36 - 0.0) & (y < 0.02 + np.abs(x - 0.5) * 0.94)
        b[out] = keep[out] * 0 + b[out] * (~np.isin(out[out], [False]))[..., None]
        return b
    return portrait("gothic", bg, 11, old=0.25, cracks=0.0)


def keeper():
    def bg(H, W):
        a = ramp(H, W, [(0, "#1c2c40"), (0.5, "#4a6a7a"), (0.72, "#a8a890"), (0.74, "#2a4a5a"), (1, "#16283a")])
        a = mix(a, "#7a9098", 0.4 * step(0, 1.2, noise(H, W, 200, 9, 4, (0.45, 1.8))))
        a = lay(a, tone(cut("o_Lighthouse", True), 0.7, 0.6), 0.84, 0.52, h=0.46)
        x, y = grid(H, W)
        b = np.exp(-((y - 0.352 - (x - 0.84) * 0.16) / (0.012 + 0.10 * np.abs(x - 0.84))) ** 2) * (x < 0.84)
        return mix(a, "#fff0b0", 0.42 * b)
    return portrait("keeper", bg, 12, 0.52, 0.97, 0.46, cracks=0.4)


def lady():
    def bg(H, W):
        a = dusk("#6a2a34", "#3a1620", "#a8505a", (0.7, 0.3))(H, W)
        x, y = grid(H, W)
        f = np.sin((x + 0.03 * np.sin(y * 6)) * 60 + 2 * noise(H, W, 200, 4)) * step(0.36, 0.3, x)
        return a * (1 + 0.28 * f * step(0.36, 0.3, x))[..., None]
    return portrait("lady", bg, 13, cracks=0.2)


def baroness():
    def bg(H, W):
        a = ramp(H, W, [(0, "#141826"), (0.7, "#3a2a44"), (1, "#181020")])
        x, y = grid(H, W)
        d = np.hypot(x - 0.24, (y - 0.22) * H / W)
        a = mix(a, "#e8d8a0", step(0.115, 0.108, d))
        a = mix(a, "#c8a870", 0.3 * np.exp(-(d / 0.2) ** 2))
        im = img(a)
        dr = ImageDraw.Draw(im)
        for cx, cy, s in ((0.72, 0.12, 0.05), (0.84, 0.22, 0.035), (0.33, 0.2, 0.03), (0.12, 0.36, 0.035)):
            for sg in (-1, 1):
                dr.polygon([(cx * W, cy * H), ((cx + sg * s) * W, (cy - s * 0.7) * H), ((cx + sg * s * 1.7) * W, (cy + s * 0.1) * H), ((cx + sg * s * 1.1) * W, (cy + s * 0.05) * H), ((cx + sg * s * 0.7) * W, (cy + s * 0.35) * H)], (10, 8, 16))
            dr.ellipse([(cx - s * 0.2) * W, (cy - s * 0.15) * H, (cx + s * 0.2) * W, (cy + s * 0.4) * H], (10, 8, 16))
        return arr(im)
    return portrait("baroness", bg, 14, cracks=0.45)


def rider():
    def bg(H, W):
        a = ramp(H, W, [(0, "#4a6a88"), (0.45, "#b8c0b0"), (0.8, "#7a7a6a"), (1, "#5a4a38")])
        a = mix(a, "#e8e0c8", 0.5 * step(-0.2, 1.0, noise(H, W, 260, 6, 5, (0.5, 1.6))))
        a = hills(H, W, 41, 0.62, ["#8a9aa0", "#6a6e64", "#5a4c3a"], 0.10, a)
        x, y = grid(H, W)
        l = 0.86 - 0.22 * x + 0.04 * noise(1, W, 110, 4)[0][None, :]
        a = mix(a, "#4a3a2c", step(0, 0.004, y - l))
        a = mix(a, "#8a745a", step(0, 0.004, y - l) * 0.5 * step(0.1, 0.8, noise(H, W, 40, 5)))
        return a
    im = img(portrait("rider", bg, 15, 0.47, 0.98, 0.52, cracks=0.2))
    text(im, (0.26 * im.width, 0.945 * im.height), "BONAPARTFISH", 44, "#c8b088", turn=6)
    return arr(im)


def lion():
    return portrait("lion", dusk("#4a5038", "#22241a", "#8a8450", (0.7, 0.3), 5), 16, 0.52, 0.98, cracks=0.3)


def frogking():
    def bg(H, W):
        a = ramp(H, W, [(0, "#2c4a3c"), (0.6, "#5a8458"), (1, "#2a4a3a")])
        return mix(a, "#a8c078", 0.4 * step(0, 1.2, noise(H, W, 120, 2)))
    a = lay(bg(896, 896), cut("frogking", True), 0.5, 0.58, w=0.9, shadow=0.4, off=(0.0, 0.04))
    return varnish(oil(a, 17, **OIL), 0.3)


def kiss():
    """Gold leaf: patches of ornament, two heads."""
    H, W = 800, 1280
    x, y = grid(H, W)
    rng = np.random.default_rng(4)
    a = np.tile(hexc("#7a5a24"), (H, W, 1)) * (1 + 0.25 * noise(H, W, 40, 2, 4))[..., None]
    a = mix(a, "#c89a3c", 0.55 * step(0.2, 1, noise(H, W, 90, 7)))
    im = img(a)
    d = ImageDraw.Draw(im)
    for _ in range(700):
        px, py, r = rng.uniform(0, W), rng.uniform(0, H), rng.uniform(2, 7)
        d.ellipse([px - r, py - r, px + r, py + r], rgb(rng.choice(["#e8c860", "#f4e090", "#a87a28"])))
    cx, cy = W * 0.5, H * 0.56
    def in_robe(px, py):
        return ((px - cx) / (W * 0.40)) ** 2 + ((py - cy) / (H * 0.47)) ** 2 < 1
    robe = Image.new("RGB", (W, H), rgb("#d8a83c"))
    e = ImageDraw.Draw(robe)
    for gy in range(0, H, 44):
        for gx in range(0, W, 44):
            left = gx < cx + 40 * math.sin(gy / 70)
            j = rng.uniform(-6, 6, 2)
            if left:  # his side: upright blocks, black, white and gold
                w2, h2 = rng.integers(12, 34), rng.integers(22, 42)
                c = rng.choice(["#1a1614", "#f2ead0", "#8a6a3a", "#e8c050", "#b08030", "#5a4a38"])
                e.rectangle([gx + j[0], gy + j[1], gx + j[0] + w2, gy + j[1] + h2], rgb(c), rgb("#5a4018"))
            else:  # hers: round flowers
                r = rng.uniform(11, 21)
                for k, c in ((1, rng.choice(["#c8443a", "#3a6aa8", "#5a9a5a", "#d87a9a", "#8a4a9a"])), (0.62, "#f0d060"), (0.3, rng.choice(["#1a3a6a", "#a82a2a"]))):
                    e.ellipse([gx + j[0] + 20 - r * k, gy + j[1] + 20 - r * k, gx + j[0] + 20 + r * k, gy + j[1] + 20 + r * k], rgb(c))
    k = ((x * W - cx) / (W * 0.41)) ** 2 + ((y * H - cy) / (H * 0.50)) ** 2 + 0.05 * noise(H, W, 60, 3)
    A = arr(im)
    A = A * (1 - step(1.02, 1.0, k))[..., None] + arr(robe) * step(1.02, 1.0, k)[..., None]
    A = mix(A, "#4a3010", np.exp(-((k - 1.01) / 0.015) ** 2) * 0.8)
    m = 40 + (np.arange(W) // 6 % 2)
    g = (y > 0.90 + 0.02 * noise(1, W, 60, 8)[0][None, :])
    A = mix(A, "#4a7a3a", g * (k > 1.02) * 1.0)
    im = img(A)
    d = ImageDraw.Draw(im)
    for _ in range(420):
        px, py = rng.uniform(0, W), rng.uniform(0.9 * H, H)
        if not in_robe(px, py):
            r = rng.uniform(4, 9)
            d.ellipse([px - r, py - r, px + r, py + r], rgb(rng.choice(["#e87aa0", "#f0e060", "#6a8ad8", "#f4f0e0", "#d8503a"])))
    A = lay(arr(im), cut("kiss"), 0.5, 0.50, w=0.94, shadow=0.45, off=(0, 0.02), soft=0.012)
    A = A * 0.55 + oil(A, 18, sizes=(8, 4, 2.4), relief=0.6) * 0.45
    return A * (1 + 0.10 * noise(H, W, 14, 9, 2))[..., None]


def adam():
    H, W = 832, 1664
    a = ramp(H, W, [(0, "#d8d4c4"), (1, "#c4c0a8")])
    a = mix(a, "#b0b8b4", 0.6 * step(-0.3, 1, noise(H, W, 240, 3)))
    x, y = grid(H, W)
    l = 0.62 + 0.75 * np.clip(x - 0.18, 0, 1) + 0.03 * noise(1, W, 120, 5)[0][None, :]
    a = mix(a, "#7a8a58", step(0, 0.01, y - l))
    a = mix(a, "#4a6a70", step(0, 0.01, y - l - 0.12))
    k = ((x - 0.80) / 0.21) ** 2 + ((y - 0.44) / 0.44) ** 2 + 0.10 * noise(H, W, 120, 7)
    a = mix(a, "#a8584a", step(1.02, 0.96, k))
    a = mix(a, "#6a2c30", step(0.95, 0.2, k) * 0.75 * step(-1, 1, noise(H, W, 90, 8)))
    for i, (px, py, w, t) in enumerate(((0.70, 0.17, 0.085, 10), (0.90, 0.14, 0.08, -14), (0.965, 0.42, 0.075, 30), (0.88, 0.80, 0.085, 6), (0.74, 0.79, 0.08, -8), (0.96, 0.66, 0.07, -20))):
        a = lay(a, tone(cut("side_" + ("NeonTetra", "Clownfish", "Guppy")[i % 3], True, i % 2 == 0, t), 0.8), px, py, w=w, shadow=0.3)
    a = lay(a, tone(cut("adam_a", True, True), 0.9), 0.23, 0.50, w=0.46, shadow=0.35, off=(-0.005, 0.03))
    a = lay(a, tone(cut("adam_b", True), 0.85), 0.70, 0.42, w=0.45, shadow=0.35, off=(-0.005, 0.02))
    a = tone(varnish(oil(a, 19, sizes=(22, 11, 5, 2.6), relief=0.3), 0.3), 0.85)
    n = np.abs(noise(H, W, 210, 31, 3))
    return a * (1 - 0.45 * step(0.010, 0.002, n) * step(0.0, 0.6, noise(H, W, 300, 32, 1)))[..., None]


def watch():
    H, W = 1024, 2048
    a = ramp(H, W, [(0, "#1a140e"), (0.6, "#2c2016"), (0.8, "#4a3622"), (1, "#2a1c10")])
    x, y = grid(H, W)
    a = mix(a, "#4a3a28", ((np.abs(x - 0.5) < 0.17) & (y < 0.72) & (y > 0.10 + 0.6 * np.abs(x - 0.5))) * 0.4)
    a = mix(a, "#caa060", 0.4 * np.exp(-((x - 0.42) ** 2 * 3 + (y - 0.95) ** 2 * 12)))
    a = lay(a, cut("watch"), 0.5, 0.53, h=1.0, shadow=0.5, off=(0.015, 0.01))
    a = lay(a, tone(cut("c_Goldfish", True), 1, 0.9), 0.555, 0.925, w=0.055, shadow=0.4)
    a = a * (1.10 - 0.85 * step(0.22, 0.60, np.abs(x - 0.47)))[..., None]
    return varnish(oil(a, 20, sizes=(22, 11, 5, 2.4), fine=0.075), 0.45, 9, 0.35)


def storm():
    H, W = 896, 1408
    x, y = grid(H, W)
    a = ramp(H, W, [(0, "#2a3440"), (0.35, "#6a7478"), (0.55, "#d8c088"), (0.62, "#4a6a68"), (1, "#122c34")])
    a = mix(a, "#1e2832", 0.75 * step(-0.2, 1.0, noise(H, W, 300, 11, 5, (0.45, 1.8)) - (y - 0.25) * 2))
    def swell(a, base, amp, seed, c, foam):
        l = base + amp * (np.sin(x * 9 + seed) * 0.6 + noise(1, W, 160, seed, 3)[0][None, :])
        k = step(0, 0.004, y - l)
        d = y - l
        b = hexc(c) * (1 + 0.35 * noise(H, W, 60, seed + 3, 3, (0.4, 1.6)))[..., None]
        a = a * (1 - k[..., None]) + b * k[..., None]
        return mix(a, "#e8f0e8", k * foam * np.exp(-(d / 0.02) ** 2) * step(-0.4, 0.6, noise(H, W, 30, seed + 4)))
    a = swell(a, 0.60, 0.030, 21, "#3a6064", 0.6)
    a = lay(a, tone(cut("o_PirateShip", True, False, 13), 0.8, 0.75), 0.55, 0.46, w=0.44)
    a = swell(a, 0.70, 0.045, 22, "#2a5058", 0.9)
    a = swell(a, 0.84, 0.05, 23, "#183a44", 1.0)
    a = lay(a, tone(cut("c_Clownfish", True, False, 24), 0.8, 0.8), 0.13, 0.62, w=0.085)
    f = np.arctan2(0.35 * np.cos(x * 9 + 21), 1)
    return varnish(oil(a, 21, way=f, wayk=0.1, **OIL), 0.4, 5, 0.25)


def starry():
    H, W = 1024, 1408
    stars = [(0.10, 0.15, 0.05), (0.27, 0.10, 0.04), (0.36, 0.28, 0.045), (0.55, 0.12, 0.045), (0.70, 0.22, 0.04), (0.14, 0.40, 0.04), (0.88, 0.17, 0.085), (0.62, 0.38, 0.03)]
    f = swirls(H, W, [(0.45, 0.34, 0.17), (0.60, 0.42, 0.12), (0.27, 0.32, 0.10)] + [(x, y, r * 1.5) for x, y, r in stars])
    x, y = grid(H, W)
    yy = y * H / W
    a = ramp(H, W, [(0, "#16305e"), (0.6, "#2c5a94"), (1, "#1a2c50")])
    a = mix(a, "#7ab0d8", 0.65 * step(0.2, 0.9, np.sin(f * 3 + noise(H, W, 70, 3) * 3)))
    a = mix(a, "#e8e8b0", 0.45 * np.exp(-((yy - 0.27 - 0.07 * np.sin(x * 9)) / 0.03) ** 2))
    for sx, sy, r in stars:
        d = np.hypot(x - sx, yy - sy * H / W)
        a = mix(a, "#f0d860", 0.85 * np.exp(-(d / r) ** 2))
        a = mix(a, "#fff8d0", step(r * 0.42, r * 0.3, d))
    a = mix(a, "#1e3a5c", step(0, 0.01, y - 0.70 - 0.05 * np.sin(x * 5 + 2)) * 1.0)
    a = mix(a, "#142a44", step(0, 0.01, y - 0.80 - 0.02 * np.sin(x * 14)) * 1.0)
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(3)
    for i in range(13):  # the town by the sea, windows lit
        px, w, h = W * (0.36 + 0.048 * i), rng.uniform(34, 52), rng.uniform(36, 70)
        by = H * 0.90
        d.rectangle([px, by - h, px + w, by], rgb("#1a2438"))
        d.polygon([(px - 6, by - h), (px + w / 2, by - h - 30), (px + w + 6, by - h)], rgb("#2a4a6a" if i % 2 else "#5a3a3a"))
        d.rectangle([px + w * 0.35, by - h * 0.62, px + w * 0.65, by - h * 0.25], rgb("#f8d860"))
    a = arr(im)
    a = lay(a, tone(cut("o_Lighthouse", True), 0.7, 0.75), 0.84, 0.70, h=0.38)
    a = lay(a, sil(cut("c_LeviathanGuppy", True, True), "#0e1c34"), 0.40, 0.40, w=0.0001)
    im = img(a)  # a jellyfish where the cypress stood
    d = ImageDraw.Draw(im)
    for i in range(9):
        q = [(W * (0.055 + 0.024 * i + 0.012 * math.sin(k * 0.5 + i)), H * (0.50 + 0.055 * k)) for k in range(10)]
        d.line(q, rgb(("#1c3a34", "#2a5a48", "#102822")[i % 3]), 20, "curve")
    d.pieslice([W * 0.02, H * 0.27, W * 0.29, H * 0.80], 180, 360, rgb("#1c4038"))
    for i in range(5):
        d.arc([W * (0.04 + 0.022 * i), H * (0.30 + 0.01 * i), W * (0.27 - 0.022 * i), H * 0.78], 185, 355, rgb("#3a7a60"), 8)
    return oil(arr(im), 22, sizes=(18, 12, 7, 3.6), length=13, way=f, wayk=0.0, jitter=0.10, relief=0.8)


def wave():
    """A woodcut: flat colours, one dark line round everything."""
    H, W = 960, 1408
    x, y = grid(H, W)
    a = ramp(H, W, [(0, "#d8cba8"), (0.35, "#e8dcba"), (0.6, "#cfc6ac"), (1, "#b8b8a4")])
    im = img(a)
    d = ImageDraw.Draw(im)
    line = rgb("#1c2c48")
    d.polygon([(W * 0.50, H * 0.70), (W * 0.615, H * 0.555), (W * 0.73, H * 0.70)], rgb("#4a6688"), line)
    d.polygon([(W * 0.583, H * 0.595), (W * 0.615, H * 0.555), (W * 0.647, H * 0.595), (W * 0.63, H * 0.60), (W * 0.615, H * 0.59), (W * 0.60, H * 0.605)], rgb("#f4f0e0"))
    def body(pts, col, stripes):
        P = _spline(pts, 200)
        d.polygon(P, rgb(col), line)
        return P
    back = body([(0.62, 1.05), (0.70, 0.80), (0.80, 0.70), (0.92, 0.66), (1.05, 0.60), (1.1, 1.1)], "#2c5a8c", 0)
    # the great wave: outer back, crest, inner hollow
    outer = _spline([(-0.05, 0.62), (0.08, 0.40), (0.20, 0.20), (0.34, 0.10), (0.48, 0.13), (0.57, 0.25)], 160)
    inner = _spline([(0.57, 0.27), (0.48, 0.24), (0.40, 0.30), (0.36, 0.45), (0.38, 0.62), (0.47, 0.78), (0.62, 0.90), (0.8, 1.0)], 160)
    d.polygon([(int(px * W), int(py * H)) for px, py in outer + inner + [(0.8, 1.1), (-0.05, 1.1)]], rgb("#2f6296"), line)
    for t in np.linspace(0.12, 0.88, 9):  # stripes that follow the hollow
        o = _spline([(-0.05 + 0.0 * t, 0.80), (0.08 + 0.02, 0.52), (0.20, 0.32), (0.31, 0.22), (0.40, 0.24)], 120)
        n = _spline([(0.05, 1.05), (0.20, 0.85), (0.30, 0.62), (0.34, 0.42), (0.42, 0.27)], 120)
        q = [((1 - t) * p[0] + t * r[0], (1 - t) * p[1] + t * r[1]) for p, r in zip(o, n)]
        d.line([(int(a_ * W), int(b_ * H)) for a_, b_ in q], rgb("#e4e8dc" if int(t * 9) % 2 else "#16345e"), 13, "curve")
    rng = np.random.default_rng(6)
    def claw(px, py, r, ang):
        """Foam that grabs."""
        for k in range(4):
            t = ang + (k - 1.5) * 0.42
            q = [(px, py), (px + r * math.cos(t), py + r * math.sin(t)), (px + 1.7 * r * math.cos(t + 0.35), py + 1.7 * r * math.sin(t + 0.35)), (px + 1.95 * r * math.cos(t + 0.75), py + 1.95 * r * math.sin(t + 0.75))]
            d.line(q, line, int(r * 0.34) + 6, "curve")
        d.ellipse([px - r * 0.62 - 3, py - r * 0.62 - 3, px + r * 0.62 + 3, py + r * 0.62 + 3], line)
        for k in range(4):
            t = ang + (k - 1.5) * 0.42
            q = [(px, py), (px + r * math.cos(t), py + r * math.sin(t)), (px + 1.7 * r * math.cos(t + 0.35), py + 1.7 * r * math.sin(t + 0.35)), (px + 1.95 * r * math.cos(t + 0.75), py + 1.95 * r * math.sin(t + 0.75))]
            d.line(q, rgb("#f6f4e8"), int(r * 0.34), "curve")
        d.ellipse([px - r * 0.62, py - r * 0.62, px + r * 0.62, py + r * 0.62], rgb("#f6f4e8"))
    crest = _spline([(0.12, 0.30), (0.20, 0.19), (0.32, 0.095), (0.46, 0.11), (0.56, 0.22), (0.585, 0.32), (0.55, 0.40)], 21)
    for i, (px, py) in enumerate(crest):
        claw(px * W, py * H, rng.uniform(26, 36), 0.35 + 1.5 * i / len(crest) + rng.uniform(-0.3, 0.3))
    for i, (px, py) in enumerate(_spline([(0.42, 0.20), (0.50, 0.25), (0.53, 0.33)], 9)):
        claw(px * W, py * H, 20, 1.4)
    for _ in range(90):
        px, py, r = rng.normal(0.62, 0.09) * W, rng.normal(0.30, 0.10) * H, rng.uniform(2.5, 6)
        d.ellipse([px - r, py - r, px + r, py + r], rgb("#f6f4e8"), line)
    for pts, c in (([(-0.05, 0.92), (0.15, 0.84), (0.35, 0.90), (0.55, 0.98), (0.8, 0.92), (1.05, 0.98), (1.05, 1.1), (-0.05, 1.1)], "#1e4676"),):
        d.polygon([(int(px * W), int(py * H)) for px, py in _spline(pts[:6], 100) + pts[6:]], rgb(c), line)
        d.line([(int(px * W), int((py + 0.02) * H)) for px, py in _spline(pts[:6], 100)], rgb("#e4e8dc"), 9, "curve")
    a = arr(im)
    a = lay(a, outline(flat(cut("koi_top", True, True, 32), 5, 1.0), 4, "#1c2c48"), 0.79, 0.44, w=0.22)
    a = lay(a, outline(flat(cut("h_0", True).crop((0, 0, 700, 330)), 5, 0.9), 5, "#1c2c48"), 0.60, 0.745, w=0.125)
    a = lay(a, outline(flat(cut("h_5", True).crop((0, 0, 700, 400)), 5, 0.9), 5, "#1c2c48"), 0.735, 0.755, w=0.15)
    a = lay(a, outline(flat(cut("o_Rowboat", True, False, -6), 4, 0.9), 4, "#1c2c48"), 0.665, 0.875, w=0.36)
    im = img(a)
    d = ImageDraw.Draw(im)
    d.rectangle([W * 0.915, H * 0.05, W * 0.965, H * 0.29], rgb("#c0442e"))
    for i, c in enumerate("大波魚"):
        text(im, (W * 0.94, H * (0.095 + 0.075 * i)), c, 46, "#f4ecd8", name="kanji")
    a = arr(im)
    fib = nd.gaussian_filter(np.random.default_rng(2).normal(size=(H, W)), (0.6, 22))
    return paper(a * (1 + fib * 0.35)[..., None], 4, 0.02)


def _spline(pts, n):
    P = np.array(pts, float)
    out = []
    for t in np.linspace(0, len(P) - 1, n):
        i = min(int(t), len(P) - 2)
        f = t - i
        a, b, c, e = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
        out.append(tuple(0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - e) * f * f + (3 * b - a - 3 * c + e) * f ** 3)))
    return out


def lilies():
    H, W = 896, 1408
    x, y = grid(H, W)
    a = ramp(H, W, [(0, "#5a7aa8"), (0.4, "#4a8a90"), (1, "#28505a")])
    a = mix(a, "#b088b8", 0.5 * step(0, 1.1, noise(H, W, 150, 3, 3, (1.8, 0.6))))
    a = mix(a, "#88b878", 0.55 * step(0.1, 1.0, noise(H, W, 130, 5, 3, (2.2, 0.5))))
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(12)
    pads = sorted([(rng.uniform(0, 1), rng.uniform(0.12, 1.0)) for _ in range(46)], key=lambda p: p[1])
    for px, py in pads:
        r = (0.03 + 0.055 * py) * W
        c = rng.choice(["#6aa060", "#4a8a5a", "#88b46a", "#3a7a62"])
        X, Y = px * W, py * H
        d.ellipse([X - r, Y - r * 0.32 + 7, X + r, Y + r * 0.32 + 9], rgb("#1e3c48"))
        d.pieslice([X - r, Y - r * 0.32, X + r, Y + r * 0.32], 20, 350, rgb(c))
        if rng.random() < 0.5:
            fc = rng.choice(["#f4e8ec", "#f0a0b8", "#f8f0c8", "#e87a9a"])
            for k in range(9):
                t = k * 0.7
                X1, Y1 = X + math.cos(t) * r * 0.26, Y - r * 0.18 + math.sin(t) * r * 0.13
                d.ellipse([X1 - r * 0.13, Y1 - r * 0.13, X1 + r * 0.13, Y1 + r * 0.13], rgb(fc))
            d.ellipse([X - r * 0.08, Y - r * 0.24, X + r * 0.08, Y - r * 0.10], rgb("#f8d850"))
    a = lay(arr(im), tone(cut("frogking", True), 0.9), 0.70, 0.60, w=0.24, shadow=0.4, off=(0, 0.02))
    a = lay(a, tone(cut("koi_top2", True, False, 12), 0.8, 0.85), 0.30, 0.74, w=0.30, alpha=0.75)
    return oil(a, 23, sizes=(16, 10, 6, 3.6), length=7, way=np.full((H, W), 0.0) + 0.3 * noise(H, W, 120, 9), wayk=0.35, jitter=0.12, relief=0.6)


def anemones():
    H, W = 1120, 896
    a = ramp(H, W, [(0, "#a8c8b0"), (0.66, "#c8dcc0"), (0.665, "#d89a30"), (1, "#c08020")])
    a = a * (1 + 0.06 * noise(H, W, 60, 4))[..., None]
    im = img(a)
    d = ImageDraw.Draw(im)
    d.line([(0, int(0.663 * H)), (W, int(0.663 * H))], rgb("#5a7aa0"), 7)
    for px, py, r, c0, c1 in ((0.32, 0.30, 0.17, "#e88a28", "#6a3a18"), (0.66, 0.24, 0.17, "#e06a30", "#4a2a18"), (0.50, 0.42, 0.15, "#f0a030", "#7a4018"), (0.22, 0.50, 0.12, "#d85a48", "#5a2a20"), (0.80, 0.46, 0.13, "#e8a838", "#6a3a18")):
        X, Y, R = px * W, py * H, r * W
        d.line([(X, Y), (0.5 * W, 0.70 * H)], rgb("#5a7a38"), 16)
        for k in range(30):
            t = k * 0.2094 + 0.1 * math.sin(k * 7)
            l = R * (1.12 + 0.2 * math.sin(k * 5))
            d.line([(X, Y), (X + l * 0.6 * math.cos(t), Y + l * 0.6 * math.sin(t)), (X + l * math.cos(t + 0.18), Y + l * math.sin(t + 0.18))], rgb(c0) if k % 3 else rgb("#f8c840"), 24, "curve")
            d.ellipse([X + l * math.cos(t + 0.18) - 10, Y + l * math.sin(t + 0.18) - 10, X + l * math.cos(t + 0.18) + 10, Y + l * math.sin(t + 0.18) + 10], rgb("#f8e0a0"))
        d.ellipse([X - R * 0.33, Y - R * 0.33, X + R * 0.33, Y + R * 0.33], rgb(c1))
    d.pieslice([0.28 * W, 0.52 * H, 0.72 * W, 0.94 * H], 0, 360, rgb("#e8b040"))
    d.rectangle([0.36 * W, 0.55 * H, 0.64 * W, 0.66 * H], rgb("#e8b040"))
    d.rectangle([0.28 * W, 0.735 * H, 0.72 * W, 0.742 * H], rgb("#5a7aa0"))
    d.chord([0.28 * W, 0.52 * H, 0.72 * W, 0.94 * H], 5, 175, rgb("#f4e4b0"))
    a = lay(arr(im), tone(cut("c_Clownfish", True), 1.0), 0.45, 0.395, w=0.20, shadow=0.3)
    f = np.arctan2(1, 0.35 * np.sin(grid(H, W)[0] * 9))
    im = img(oil(a, 24, sizes=(20, 13, 7, 3.4), length=9, way=f, wayk=0.0, jitter=0.09, relief=0.9))
    text(im, (0.5 * W, 0.805 * H), "Finncent", 60, "#3a5a90")
    return arr(im)


def stilllife():
    H, W = 896, 1152
    x, y = grid(H, W)
    a = ramp(H, W, [(0, "#1c1814"), (0.6, "#30261c"), (0.68, "#4a2620"), (1, "#7a3a2c")])
    f = np.sin((x * 1.2 + 0.3 * np.sin(y * 9)) * 26 + 2 * noise(H, W, 160, 3))
    a = a * (1 + 0.25 * f * step(0.68, 0.74, y))[..., None]
    a = lay(a, tone(cut("o_Skull", True), 0.7, 0.95), 0.18, 0.66, w=0.23, shadow=0.7, off=(0.03, 0.02))
    a = lay(a, tone(cut("o_Conch", True), 1.1, 0.95), 0.83, 0.75, w=0.22, shadow=0.6, off=(0.03, 0.02))
    cx, cy, r = 0.51, 0.45, 0.255
    d = np.hypot(x - cx, (y - cy) * H / W)
    b = step(r, r - 0.004, d)
    a = mix(a, "#5a7a78", b * 0.55)
    a = mix(a, "#a8c4b8", b * 0.35 * step(0.30, 0.32, y) * step(-0.2, 0.2, x - cx + 0.1))
    a = lay(a, cut("c_Goldfish", True, True), 0.51, 0.50, w=0.27)
    a = mix(a, "#dfeee4", b * 0.5 * np.exp(-((d - r + 0.006) / 0.006) ** 2))
    a = mix(a, "#ffffff", 0.85 * np.exp(-(((x - cx + 0.13) / 0.022) ** 2 + ((y - cy + 0.15) / 0.05) ** 2)))
    a = mix(a, "#ffffff", 0.4 * np.exp(-(((x - cx - 0.14) / 0.012) ** 2 + ((y - cy - 0.12) / 0.06) ** 2)))
    a = mix(a, "#d8e4d8", 0.8 * np.exp(-((((x - cx) / 0.15) ** 2 + ((y - 0.165) / 0.022) ** 2 - 1) / 0.18) ** 2) * (y > 0.12))
    im = img(a)
    dr = ImageDraw.Draw(im)
    dr.rectangle([0.735 * W, 0.40 * H, 0.775 * W, 0.70 * H], rgb("#e8dcb8"))
    dr.ellipse([0.735 * W, 0.39 * H, 0.775 * W, 0.41 * H], rgb("#f4e8c8"))
    dr.line([(0.755 * W, 0.39 * H), (0.757 * W, 0.355 * H)], (30, 20, 16), 4)
    for px, py, q in ((0.31, 0.83, 0.052), (0.40, 0.87, 0.052)):
        dr.ellipse([(px - q) * W, (py - q * 0.95) * H, (px + q) * W, (py + q * 1.15) * H], rgb("#e8c030"))
    a = arr(im)
    a = mix(a, "#fff4c0", 0.95 * np.exp(-(((x - 0.757) / 0.010) ** 2 + ((y - 0.325) / 0.036) ** 2)))
    a = mix(a, "#f0a040", 0.35 * np.exp(-(((x - 0.757) / 0.09) ** 2 + ((y - 0.33) / 0.11) ** 2)))
    return varnish(oil(a, 25, sizes=(20, 10, 5, 2.6), fine=0.08), 0.5, 7, 0.4)


def pond():
    """A garden pond in the evening, with a little red bridge."""
    H, W = 896, 1280
    x, y = grid(H, W)
    a = ramp(H, W, [(0, "#f0c890"), (0.32, "#e8a878"), (0.5, "#5a7a50"), (0.62, "#4a7a80"), (1, "#1e4450")])
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(8)
    for i in range(60):
        px, py, r = rng.uniform(0, 1) * W, rng.uniform(0.28, 0.47) * H, rng.uniform(40, 110)
        d.ellipse([px - r, py - r * 0.8, px + r, py + r * 0.8], rgb(rng.choice(["#4a6a3a", "#6a8a48", "#38583a", "#88a050", "#b88a4a"])))
    for i in range(16):
        px = rng.choice([rng.uniform(0, 0.2), rng.uniform(0.82, 1)]) * W
        for k in range(12):
            t = rng.normal(0, 0.18)
            d.line([(px + k * 6, H * 0.72), (px + k * 6 + math.sin(t) * 200, H * 0.72 - 230 * math.cos(t))], rgb(rng.choice(["#3a5a34", "#5a7a40", "#2c4a30"])), 6)
    a = arr(im)
    l = 0.52 + 0.02 * np.sin(x * 9)
    refl = a[np.clip((2 * l * H - y * H).astype(int), 0, H - 1), np.arange(W)[None, :].repeat(H, 0)]
    k = step(0, 0.008, y - l)
    a = a * (1 - k[..., None]) + (refl * 0.5 + hexc("#1e4a58") * 0.5) * k[..., None]
    a = mix(a, "#f8d8a0", k * 0.35 * step(0.9, 1.6, noise(H, W, 30, 4, 2, (0.3, 3)) + 0.7))
    im = img(a)
    d = ImageDraw.Draw(im)
    for o, c, w in ((0.0, "#a83a28", 26), (-0.075, "#c84a30", 14)):
        q = [((0.24 + 0.52 * t) * W, (0.555 + o - 0.17 * math.sin(math.pi * t)) * H) for t in np.linspace(0, 1, 40)]
        d.line(q, rgb(c), w, "curve")
    for t in np.linspace(0.04, 0.96, 9):
        X, Y = (0.24 + 0.52 * t) * W, (0.555 - 0.17 * math.sin(math.pi * t)) * H
        d.line([(X, Y), (X, Y - 0.085 * H)], rgb("#8a2c20"), 11)
    a = lay(arr(im), tone(cut("koi_top2", True, False, 8), 0.9, 0.9), 0.36, 0.80, w=0.30, alpha=0.85)
    a = lay(a, tone(cut("koi_top", True, True, 24), 0.9, 0.8), 0.68, 0.88, w=0.24, alpha=0.75)
    return varnish(oil(a, 26, sizes=(18, 11, 6, 3.2), jitter=0.08), 0.15)


def mondrian():
    H = W = 800
    im = Image.new("RGB", (W, H), rgb("#f2ede0"))
    d = ImageDraw.Draw(im)
    for q, c in (((0, 0, 250, 300), "#d8352a"), ((560, 0, 800, 200), "#f2ede0"), ((250, 520, 560, 800), "#f0c828"), ((560, 200, 800, 520), "#2a4a9c"), ((0, 640, 250, 800), "#f0c828")):
        d.rectangle(q, rgb(c))
    ink = rgb("#16161a")
    for a, b, w in (((250, 0), (250, 800), 22), ((560, 0), (560, 800), 18), ((0, 300), (560, 300), 20), ((250, 520), (800, 520), 24), ((560, 200), (800, 200), 16), ((0, 640), (250, 640), 18), ((680, 520), (680, 800), 14)):
        d.line([a, b], ink, w)
    # a fish that thinks nobody sees it
    d.polygon([(290, 410), (350, 345), (460, 345), (520, 410), (460, 475), (350, 475)], rgb("#d8352a"))
    d.line([(290, 410), (350, 345), (460, 345), (520, 410), (460, 475), (350, 475), (290, 410), (350, 345)], ink, 14, "curve")
    d.ellipse([452, 380, 486, 414], rgb("#f2ede0"), ink, 7)
    d.ellipse([466, 392, 478, 404], ink)
    return oil(arr(im), 27, sizes=(16, 8, 4, 2.6), jitter=0.02, relief=0.35, fine=0.05) * (1 + 0.02 * noise(H, W, 30, 3))[..., None]


def rex():
    """Leonardo's study of proportions. The arms fall short."""
    H = W = 896
    a = np.tile(hexc("#d8bc86"), (H, W, 1)) * (1 + 0.10 * noise(H, W, 130, 3, 4))[..., None]
    im = img(a).convert("RGBA")
    d = ImageDraw.Draw(im)
    ink = rgb("#4a2e18")
    for r in (0, 3):
        d.ellipse([W * 0.13 + r, H * 0.10 + r, W * 0.87 - r, H * 0.84 - r], outline=ink + (190,), width=2)
        d.rectangle([W * 0.19 + r, H * 0.20 + r, W * 0.81 - r, H * 0.84 - r], outline=ink + (190,), width=2)
    s = cut("rex", True)
    k = 0.63 * H / s.height
    sk = sketch(s.resize((int(s.width * k), int(s.height * k)), Image.LANCZOS), "#4a2e18")
    body = sil(s.resize(sk.size, Image.LANCZOS), "#e4cc9a")
    pos = (int(W * 0.5 - sk.width / 2), int(H * 0.205))
    im.alpha_composite(body, pos)
    im.alpha_composite(sk, pos)
    d = ImageDraw.Draw(im)
    for sg in (-1, 1):  # what they would have to be
        x0, y0 = W * (0.5 + sg * 0.035), H * 0.50
        for t in (0.0, -0.42):
            x1, y1 = W * (0.5 + sg * 0.31), H * (0.50 + t * 0.42)
            for i in range(14):
                u, v = i / 14, (i + 0.55) / 14
                d.line([(x0 + (x1 - x0) * u, y0 + (y1 - y0) * u), (x0 + (x1 - x0) * v, y0 + (y1 - y0) * v)], ink + (170,), 3)
    rng = np.random.default_rng(3)
    def scrawl(x0, x1, y0, n):
        for i in range(n):
            X, Y = x0, y0 + i * 20
            while X < x1 - rng.uniform(0, 40):
                w = rng.uniform(16, 46)
                q = [(X + u, Y + 4.5 * math.sin(u * 0.55 + rng.uniform(0, 6)) - 4 * (rng.random() < 0.12)) for u in np.arange(0, w, 2.5)]
                d.line(q, ink + (200,), 2)
                X += w + 9
    scrawl(W * 0.10, W * 0.90, H * 0.035, 3)
    scrawl(W * 0.10, W * 0.90, H * 0.885, 4)
    out = im.convert("RGB")
    text(out, (W * 0.5, H * 0.862), "TOO SHORT · TOO SHORT", 22, "#4a2e18", track=4)
    return varnish(paper(arr(out), 6, 0.05, worn=1.0), 0.25)


def banana():
    H, W = 832, 1152
    a = np.tile(hexc("#d8c69a"), (H, W, 1)) * (1 + 0.04 * noise(H, W, 200, 3))[..., None]
    a = lay(a, tone(cut("c_Bananafish", True), 0.95), 0.5, 0.42, w=0.80, shadow=0.35, off=(0.012, 0.03), soft=0.02)
    a = oil(a, 28, sizes=(18, 9, 4, 2.4), relief=0.25, jitter=0.03, fine=0.06)
    im = img(a)
    text(im, (W * 0.5, H * 0.83), "Ceci n'est pas une banane.", 68, "#3a2a1c", fit=W * 0.78)
    return varnish(arr(im), 0.2)


def popart():
    S = 512
    out = np.zeros((2 * S, 2 * S, 3))
    a = np.asarray(cut("c_Blobfish", True), float) / 255
    for i, (bg, cs) in enumerate((("#f4d820", ["#1a2a6a", "#e8308a", "#f890b8", "#fff0d8"]), ("#e83a5a", ["#1c3a34", "#28a090", "#78e0c0", "#f8f8c0"]), ("#28b8d0", ["#4a1448", "#f07020", "#f8c030", "#fff8d8"]), ("#7a3ab8", ["#2a1048", "#48b830", "#c8f048", "#fff0f8"]))):
        im = cut("c_Blobfish", True)
        k = min(0.94 * S / im.width, 0.86 * S / im.height)
        im = im.resize((int(im.width * k), int(im.height * k)), Image.LANCZOS)
        a = np.asarray(im, float) / 255
        g = blur(a[..., :3] @ np.array([0.3, 0.59, 0.11]), 1.5)
        c = np.zeros((*g.shape, 3)) + hexc(cs[0])
        for lim, col in zip((0.30, 0.46, 0.72), cs[1:]):
            c = mix(c, col, step(lim - 0.008, lim + 0.008, g))
        t = Image.fromarray((np.dstack([c, a[..., 3]]) * 255).astype(np.uint8), "RGBA")
        q = np.tile(hexc(bg), (S, S, 1))
        q = lay(q, sil(t, cs[0]), 0.535, 0.53, w=t.width / S)
        q = lay(q, t, 0.5, 0.5, w=t.width / S)
        out[(i // 2) * S:(i // 2 + 1) * S, (i % 2) * S:(i % 2 + 1) * S] = q
    y, x = np.mgrid[0:2 * S, 0:2 * S]
    return paper(out, 3, 0.02) * (1 - 0.04 * ((x // 3 + y // 3) % 2))[..., None]


# name → (function, width, height in the game's atlas)
ALL = dict(barnaby=(barnaby, 512, 640), pearl=(pearl, 448, 560), mona=(mona, 448, 560), admiral=(admiral, 448, 560), vincent=(vincent, 448, 560), scream=(scream, 448, 560), gothic=(gothic, 448, 560),
           keeper=(keeper, 448, 560), lady=(lady, 448, 560), baroness=(baroness, 448, 560), rider=(rider, 448, 560), lion=(lion, 448, 560), frogking=(frogking, 448, 448), kiss=(kiss, 640, 400), adam=(adam, 832, 416),
           watch=(watch, 1024, 512), storm=(storm, 704, 448), starry=(starry, 704, 512), wave=(wave, 704, 480), lilies=(lilies, 704, 448), anemones=(anemones, 448, 560), stilllife=(stilllife, 576, 448),
           pond=(pond, 640, 448), mondrian=(mondrian, 400, 400), rex=(rex, 448, 448), banana=(banana, 576, 416), popart=(popart, 512, 512))

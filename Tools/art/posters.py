"""Posters, photographs, charts, signs and needlework for the walls: clean print instead of paint (see gallery.py for the oils)."""
from paint import *
from gallery import _spline

PW, PH = 832, 1152


def sheet(c, W=PW, H=PH):
    return np.tile(hexc(c), (H, W, 1)).astype(float)


def rays(a, cx, cy, n, c, k=1.0, turn=0.0):
    H, W = a.shape[:2]
    x, y = grid(H, W)
    t = np.arctan2((y - cy) * H, (x - cx) * W) + turn
    return mix(a, c, step(-0.02, 0.02, np.sin(t * n)) * k)


def disc(a, cx, cy, r, c, soft=0.002, k=1.0):
    """r in parts of the width."""
    H, W = a.shape[:2]
    x, y = grid(H, W)
    return mix(a, c, step(r + soft, r - soft, np.hypot(x - cx, (y - cy) * H / W)) * k)


def band(a, y0, y1, c, wob=0.0, f=8, ph=0.0):
    H, W = a.shape[:2]
    x, y = grid(H, W)
    e = wob * np.sin(x * f + ph)
    return mix(a, c, step(-0.0015, 0.0015, y - y0 - e) * step(0.0015, -0.0015, y - y1 - (e if y1 < 1 else 0)))


def rim(a, w, c, inset=0.0, k=1.0):
    H, W = a.shape[:2]
    y, x = np.mgrid[0:H, 0:W]
    d = np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y)) - inset
    return mix(a, c, ((d >= 0) & (d < w)) * k)


def words(a, *rows):
    """rows = (x, y, text, size, colour, options); x, y in parts of the picture, size in pixels."""
    im = img(a)
    for r in rows:
        o = dict(r[5]) if len(r) > 5 else {}
        if "fit" in o:
            o["fit"] *= im.width
        text(im, (r[0] * im.width, r[1] * im.height), r[2], r[3], r[4], **o)
    return arr(im)


# ---------------------------------------------------------------- travel posters
def harbour():
    a = ramp(PH, PW, [(0, "#f2b45a"), (0.55, "#f8dc9c"), (0.56, "#2a7a8a"), (1, "#154a5e")])
    a = np.where((grid(PH, PW)[1] < 0.56)[..., None], rays(a, 0.36, 0.50, 26, "#f6c878", 0.8), a)
    a = disc(a, 0.36, 0.44, 0.17, "#fff2c8")
    a = band(a, 0.56, 1, "#1f6a7c")
    for i in range(7):
        a = band(a, 0.585 + 0.026 * i, 0.590 + 0.026 * i, "#f4d8a0" if i < 4 else "#4a9aa8", 0.004, 14, i)
    im = img(a)
    d = ImageDraw.Draw(im)
    cols = ["#d8553a", "#f4e8cc", "#e8a83c", "#3a8a8a", "#c8dcd0", "#e87a5a"]
    rng = np.random.default_rng(5)
    x = -20
    while x < PW * 0.58:  # the harbour front
        w, h = rng.integers(60, 100), rng.integers(80, 170)
        c = cols[rng.integers(0, 6)]
        y0 = PH * 0.585
        d.rectangle([x, y0 - h, x + w, y0], rgb(c))
        d.polygon([(x, y0 - h), (x + w / 2, y0 - h - 36), (x + w, y0 - h)], rgb("#8a3426"))
        for wx in range(2):
            for wy in range(int(h // 48)):
                d.rectangle([x + 13 + wx * (w - 40), y0 - h + 14 + wy * 44, x + 27 + wx * (w - 40), y0 - h + 34 + wy * 44], rgb("#2a4a5a"))
        x += w
    d.rectangle([0, PH * 0.585, PW * 0.60, PH * 0.60], rgb("#5a4a40"))
    d.polygon([(PW * 0.55, PH * 0.83), (PW * 0.70, PH * 0.63), (PW * 1.0, PH * 0.58), (PW, PH * 0.83)], rgb("#2c4a44"))
    a = arr(im)
    a = lay(a, flat(cut("o_Lighthouse", True), 5, 1.1), 0.82, 0.40, h=0.50)
    a = lay(a, flat(cut("o_Rowboat", True), 5, 1.1), 0.30, 0.715, w=0.30)
    a = lay(a, flat(cut("h_2", True).crop((0, 0, 900, 470)), 6, 1.1), 0.30, 0.655, w=0.16)
    a = lay(a, flat(cut("o_Rowboat", True), 5, 1.1).crop((0, 330, 2000, 2000)) if False else flat(cut("o_Rowboat", True), 5, 1.1), 0.30, 0.715, w=0.30)
    a = band(a, 0.80, 1, "#f6ecd0")
    a = words(a, (0.5, 0.865, "HARBOUR HEIGHTS", 100, "#c8432c", dict(fit=0.86)), (0.5, 0.94, "COME FOR THE SEA · STAY FOR THE SMELL", 38, "#1f5a6a", dict(name="i700", fit=0.84, track=2)))
    return paper(rim(rim(a, 22, "#f6ecd0"), 5, "#c8432c", 26), 3, 0.025, worn=0.5)


def zoo():
    a = ramp(PH, PW, [(0, "#2a6a4a"), (1, "#8ab84a")])
    a = rays(a, 0.5, 0.52, 22, "#9ac85a", 0.45)
    a = disc(a, 0.5, 0.42, 0.40, "#f6d868")
    a = lay(a, flat(cut("z_Giraffe", True), 6, 1.15), 0.77, 0.42, h=0.60)
    a = lay(a, flat(cut("z_Elephant", True, True), 6, 1.1), 0.27, 0.55, w=0.52)
    a = lay(a, flat(cut("z_Lion", True), 6, 1.15), 0.57, 0.63, w=0.46)
    a = lay(a, flat(cut("z_Penguin", True), 6, 1.1), 0.14, 0.70, w=0.17)
    a = lay(a, flat(cut("z_Macaw", True), 6, 1.2), 0.42, 0.27, w=0.13)
    a = lay(a, flat(cut("z_Meerkat", True), 6, 1.1), 0.90, 0.70, w=0.14)
    a = band(a, 0.76, 1, "#1f4a34", 0.006, 11)
    a = words(a, (0.5, 0.085, "WILDWOOD", 170, "#fff6d8", dict(edge="#1f4a34", ew=9, bend=0.05, fit=0.86)), (0.5, 0.85, "ZOO", 190, "#f6d868", dict(track=26)), (0.5, 0.952, "PLEASE DO NOT TELL THE PENGUINS ABOUT FISH SHOPS", 32, "#e8f4c8", dict(name="i700", fit=0.86)))
    return paper(rim(a, 20, "#fff6d8"), 4, 0.025)


def bay():
    a = ramp(PH, PW, [(0, "#78d8e8"), (0.4, "#2a9ac8"), (1, "#0e3a6a")])
    x, y = grid(PH, PW)
    b = np.sin((x - 0.5 + 0.02) / (y + 0.25) * 24) * step(0.95, 0.0, y)
    a = mix(a, "#c8f4f8", 0.28 * step(0.1, 0.9, b))
    a = lay(a, flat(cut("ray_top", True, False, 10), 6, 1.2), 0.55, 0.34, w=0.72)
    a = lay(a, flat(cut("c_BambooShark", True, True, 8), 6, 1.1), 0.36, 0.55, w=0.58)
    for i, (px, py, w) in enumerate(((0.16, 0.24, 0.10), (0.26, 0.30, 0.08), (0.12, 0.34, 0.07), (0.86, 0.60, 0.13), (0.76, 0.66, 0.09))):
        a = lay(a, flat(cut(("side_BlueTang", "side_Clownfish", "side_Angelfish")[i % 3], True), 5, 1.3), px, py, w=w)
    im = img(a)
    d = ImageDraw.Draw(im)
    for px, h in ((0.05, 0.16), (0.14, 0.11), (0.90, 0.18), (0.98, 0.12), (0.80, 0.09)):
        for k in range(4):
            q = [((px + 0.014 * k + 0.012 * math.sin(t * 3 + k)) * PW, (0.80 - h * t * (1 - 0.12 * k)) * PH) for t in np.linspace(0, 1, 14)]
            d.line(q, rgb(("#e85a6a", "#f0a040", "#2a8a7a")[int(px * 100) % 3]), 15, "curve")
    a = band(arr(im), 0.79, 1, "#f8e8b8", 0.005, 13)
    a = words(a, (0.5, 0.10, "SEA LIFE BAY", 140, "#ffffff", dict(edge="#0e4a7a", ew=8, bend=0.04, fit=0.88)), (0.5, 0.875, "OCEAN PARK", 130, "#e8503a", dict(fit=0.80)), (0.5, 0.952, "FIVE GIANT TANKS. ONE VERY SMALL TOWEL.", 34, "#1a4a6a", dict(name="i700", fit=0.84)))
    return paper(rim(a, 20, "#f8e8b8"), 5, 0.025)


def splash():
    a = rays(sheet("#ffd02c"), 0.5, 0.45, 18, "#ffb81c")
    a = band(a, 0.62, 1, "#28b0e0", 0.018, 16)
    a = band(a, 0.67, 1, "#1a86c0", 0.018, 15, 2)
    a = lay(a, outline(flat(cut("n_Shark", True), 7, 1.1), 12, "#ffffff"), 0.5, 0.49, h=0.60)
    im = img(a)
    d = ImageDraw.Draw(im)
    cx, cy = 0.5 * PW, 0.655 * PH
    for i in range(12):
        c = "#f4f4f4" if i % 2 else "#e8402c"
        d.arc([cx - 330, cy - 105, cx + 330, cy + 105], -8 + i * 16.4, 9 + i * 16.4, rgb(c), 76)
    rng = np.random.default_rng(3)
    for _ in range(40):
        t, r0 = rng.uniform(-math.pi, 0), rng.uniform(300, 430)
        X, Y, r = cx + r0 * math.cos(t), cy + r0 * math.sin(t) * 0.9, rng.uniform(5, 17)
        d.ellipse([X - r, Y - r * 1.2, X + r, Y + r], rgb("#ffffff"), rgb("#1a86c0"), 4)
    a = band(arr(im), 0.735, 1, "#1470a8", 0.015, 17, 1)
    a = words(a, (0.5, 0.095, "SPLASHTOPIA", 150, "#e8402c", dict(edge="#ffffff", ew=10, bend=0.045, fit=0.88)), (0.5, 0.835, "GET WET WITH TONY", 90, "#ffffff", dict(fit=0.86)), (0.5, 0.93, "TONY IS NOT RESPONSIBLE. FOR ANYTHING. EVER.", 34, "#c8ecfc", dict(name="i700", fit=0.86)))
    return paper(a, 6, 0.02)


# ---------------------------------------------------------------- music and pictures
def surf():
    a = ramp(PH, PW, [(0, "#e8522e"), (0.35, "#f58a3a"), (0.62, "#fbcf6a"), (1, "#fbcf6a")])
    for i, (r, c) in enumerate(((0.36, "#f8b84a"), (0.29, "#fbd878"), (0.22, "#fff0b8"))):
        a = disc(a, 0.5, 0.44, r, c)
    a = band(a, 0.60, 1, "#1f8a8c", 0.02, 8)
    a = band(a, 0.66, 1, "#176a72", 0.02, 9, 2)
    im = img(a)
    d = ImageDraw.Draw(im)
    for px, s in ((0.10, 1), (0.92, -1)):  # palms
        q = [((px + s * 0.05 * math.sin(t * 1.4)) * PW, (0.66 - 0.42 * t) * PH) for t in np.linspace(0, 1, 16)]
        d.line(q, rgb("#2a1a24"), 20, "curve")
        X, Y = q[-1]
        for k in range(7):
            t = -math.pi * k / 6
            p = [(X + 130 * u * math.cos(t), Y + 110 * u * math.sin(t) + 90 * u * u) for u in np.linspace(0, 1, 10)]
            d.line(p, rgb("#2a1a24"), 15, "curve")
    a = arr(im)
    for n, x, y, w, fl in (("h_8", 0.20, 0.535, 0.30, False), ("h_4", 0.82, 0.54, 0.36, True), ("h_0", 0.5, 0.50, 0.27, False)):
        a = lay(a, outline(flat(cut(n, True, fl), 6, 1.15), 8, "#2a1a24"), x, y, w=w)
    a = band(a, 0.70, 1, "#0f4a56", 0.02, 9, 4)
    a = words(a, (0.5, 0.075, "FINN & THE FLIPPERS", 110, "#fff6d8", dict(edge="#2a1a24", ew=8, bend=0.04, fit=0.90)), (0.5, 0.80, "SURF 'N' SCRUB", 130, "#fbcf6a", dict(fit=0.86)),
              (0.5, 0.885, "BEACH STAGE · SATURDAY · 8 PM", 44, "#ffffff", dict(name="i800", fit=0.80)), (0.5, 0.94, "BRING YOUR OWN SPONGE", 34, "#78d8d0", dict(name="i700", track=3)))
    return paper(a, 7, 0.03, fold=True, worn=0.4)


def jazz():
    a = sheet("#1c2a4a")
    x, y = grid(PH, PW)
    a = mix(a, "#e8b84a", step(0.0, 0.004, 0.10 + 0.28 * y - np.abs(x - 0.5)) * 0.95)
    a = mix(a, "#f4d88a", step(0.0, 0.004, 0.04 + 0.20 * y - np.abs(x - 0.5)) * 0.8)
    s = flat(cut("c_CherryShrimp", True, True, -52), 5, 1.2)
    a = lay(a, outline(s, 6, "#1c2a4a"), 0.50, 0.43, h=0.50)
    im = img(a)
    d = ImageDraw.Draw(im)
    def horn(x0, y0, k, c):  # a trumpet
        P = lambda *q: [(x0 + u * k, y0 + v * k) for u, v in q]
        d.line(P((0, 0), (150, -60)), rgb("#1c2a4a"), int(26 * k))
        d.line(P((0, 0), (150, -60)), rgb(c), int(14 * k))
        d.polygon(P((140, -76), (240, -140), (268, -72), (160, -40)), rgb(c), rgb("#1c2a4a"))
        d.arc([x0 + 20 * k, y0 - 40 * k, x0 + 120 * k, y0 + 30 * k], 0, 360, rgb(c), int(11 * k))
        for i in range(3):
            d.line(P((52 + 24 * i, -26 - 10 * i), (42 + 24 * i, -66 - 10 * i)), rgb(c), int(10 * k))
    horn(560, 330, 1.0, "#f8c83a")
    for i, (px, py) in enumerate(((0.12, 0.24), (0.20, 0.42), (0.84, 0.50), (0.90, 0.13))):
        X, Y = px * PW, py * PH
        d.ellipse([X - 26, Y - 18, X + 26, Y + 18], rgb("#e8503a"))
        d.line([(X + 22, Y), (X + 22, Y - 100)], rgb("#e8503a"), 9)
        d.line([(X + 22, Y - 100), (X + 66, Y - 74)], rgb("#e8503a"), 15)
    a = band(arr(im), 0.70, 1, "#e8503a")
    a = words(a, (0.5, 0.77, "SHRIMP LOUIS", 130, "#fff2d0", dict(fit=0.88)), (0.5, 0.86, "QUARTET", 110, "#1c2a4a", dict(track=20, fit=0.88)), (0.5, 0.94, "TEN LEGS OF PURE RHYTHM · LIVE AT THE BLUE GILL", 34, "#fff2d0", dict(name="i700", fit=0.88)))
    return paper(a, 8, 0.03, worn=0.6)


def metal():
    a = ramp(PH, PW, [(0, "#120c14"), (0.5, "#4a1018"), (1, "#0c080e")])
    a = mix(a, "#e8502a", 0.4 * step(0.4, 1.6, noise(PH, PW, 170, 5, 5)))
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(9)
    for sx in (0.12, 0.88, 0.70):
        q = [(sx * PW, 0)]
        for i in range(9):
            q.append((q[-1][0] + rng.uniform(-70, 70), q[-1][1] + PH * 0.075))
        d.line(q, rgb("#ffd8a0"), 16)
        d.line(q, rgb("#fffbe8"), 7)
    a = arr(im)
    a = lay(a, outline(tone(cut("c_BoneKoi", True, True, 10), 0.9, 1.25), 6, "#e8502a"), 0.36, 0.62, w=0.58)
    a = lay(a, outline(tone(cut("c_ToothyTetra", True, False, -8), 1.1, 1.2), 6, "#e8502a"), 0.70, 0.70, w=0.52)
    a = lay(a, outline(tone(cut("c_AbyssalAngler", True), 1.1, 1.5), 7, "#e8502a"), 0.5, 0.46, w=0.62)
    im = img(a)
    t = Image.new("RGB", (PW, 330))
    text(t, (PW / 2, 170), "THE GILLOTINES", 190, "#ffffff", fit=PW * 0.90)
    m = np.asarray(t.convert("L"), float) / 255
    hh, ww = m.shape  # spikes grow out of the letters, up and down
    sp = m.copy()
    top, low = m[:150], m[190:]
    for i in range(1, 44):
        k = (np.abs((np.arange(ww) / 21) % 1 - 0.5) < 0.5 * (1 - i / 44))[None, :]
        up, dn = np.zeros_like(m), np.zeros_like(m)
        edge = m * (np.arange(hh)[:, None] < 125)
        up[:-i] = edge[i:] * (np.arange(hh)[:-i, None] < 118)
        edge = m * (np.arange(hh)[:, None] > 205)
        dn[i:] = edge[:-i] * (np.arange(hh)[i:, None] > 212)
        sp = np.maximum(sp, np.maximum(up, dn) * k)
    A = arr(im)
    chrome = ramp(330, PW, [(0.2, "#ffffff"), (0.48, "#a8b0c0"), (0.52, "#4a4a58"), (0.8, "#e8e0d8")])
    glow = blur(sp, 9)
    A[40:370] = mix(A[40:370], "#e83a1c", np.clip(glow * 1.3, 0, 1))
    A[40:370] = A[40:370] * (1 - sp[..., None]) + chrome * sp[..., None]
    A = words(A, (0.5, 0.875, "LOUDER THAN THE FILTER TOUR", 74, "#f4d8a0", dict(fit=0.88)), (0.5, 0.945, "EARPLUGS $2 · FINS OFF THE STAGE", 36, "#e8502a", dict(name="i800", fit=0.80)))
    return paper(A, 9, 0.04, fold=True, worn=0.5)


def bmovie():
    a = ramp(PH, PW, [(0, "#2a1a4a"), (0.35, "#b83a4a"), (0.62, "#f8b040"), (1, "#f8b040")])
    a = mix(a, "#ffd870", 0.4 * step(0.2, 1.2, noise(PH, PW, 200, 4, 4, (0.5, 1.6))))
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(11)
    for lay_, c, w, top in ((0, "#8a2a44", (50, 90), (0.52, 0.62)), (1, "#4a1a3a", (60, 110), (0.60, 0.70))):
        x = -10
        while x < PW:
            bw = rng.integers(*w)
            t = rng.uniform(*top) * PH
            d.rectangle([x, t, x + bw, PH], rgb(c))
            for wy in range(int(t) + 14, int(PH * 0.8), 30):
                for wx in range(int(x) + 10, int(x + bw) - 14, 22):
                    if rng.random() < 0.45:
                        d.rectangle([wx, wy, wx + 9, wy + 14], rgb("#f8d060"))
            x += bw + 4
    a = arr(im)
    a = lay(a, outline(flat(cut("c_CherryShrimp", True, False, 30), 6, 1.25), 7, "#2a0e1c"), 0.50, 0.44, w=1.02)
    im = img(a)
    d = ImageDraw.Draw(im)
    x = 0
    while x < PW:
        bw = rng.integers(70, 130)
        t = rng.uniform(0.66, 0.74) * PH
        d.rectangle([x, t, x + bw, PH], rgb("#240e20"))
        for wy in range(int(t) + 14, int(PH * 0.8), 32):
            for wx in range(int(x) + 12, int(x + bw) - 14, 24):
                if rng.random() < 0.4:
                    d.rectangle([wx, wy, wx + 10, wy + 15], rgb("#ffe080"))
        x += bw + 3
    a = arr(im)
    for i, (n, px, w) in enumerate((("n_Chef", 0.16, 0.17), ("h_7", 0.36, 0.24), ("n_Dentist", 0.60, 0.15), ("n_Student" if False else "n_Dave", 0.82, 0.20))):
        a = lay(a, outline(flat(cut(n, True), 6, 1.1), 5, "#240e20"), px, 0.80, w=w)
    a = band(a, 0.845, 1, "#1a0a16")
    a = words(a, (0.5, 0.055, "ATTACK OF THE", 74, "#fff2c0", dict(fit=0.6, track=4)), (0.5, 0.145, "50 FT SHRIMP", 170, "#ffe03a", dict(edge="#a81c2a", ew=10, fit=0.90, bend=0.03)),
              (0.5, 0.90, "THE COCKTAIL SAUCE WAS NOT ENOUGH", 56, "#ffe03a", dict(fit=0.86)), (0.5, 0.955, "IN GLORIOUS PRAWN-O-RAMA", 34, "#ffffff", dict(name="i800", track=4)))
    return paper(a, 10, 0.03, fold=True, worn=0.7)


# ---------------------------------------------------------------- to learn from
def _chart(title, sub, names, cuts, bg, ink, seed):
    a = sheet(bg)
    a = words(a, (0.5, 0.058, title, 74, ink, dict(fit=0.88)), (0.5, 0.108, sub, 29, ink, dict(name="i600", fit=0.84)))
    for i, (n, c) in enumerate(zip(names, cuts)):
        X, Y = 0.19 + 0.31 * (i % 3), 0.225 + 0.205 * (i // 3)
        im = cut(c, True)
        w = min(0.25, 0.125 * im.width / im.height * PH / PW)
        a = lay(a, tone(im, 1.05, 1.05), X, Y, w=w, shadow=0.18, off=(0.006, 0.006), soft=0.006)
        a = words(a, (X, Y + 0.083, n, 27, ink, dict(name="i700", fit=0.28)))
    return paper(rim(a, 4, ink, 24), seed, 0.02, fold=True, worn=0.35)


def fishchart():
    return _chart("KNOW YOUR FISH", "IF IT IS NOT ON HERE, IT MAY BE A ROCK", ["Goldfish", "Neon Tetra", "Guppy", "Betta", "Angelfish", "Discus", "Clownfish", "Blue Tang", "Pufferfish", "Koi", "Axolotl*", "Lionfish"],
                  ["side_" + n for n in "Goldfish NeonTetra Guppy Betta Angelfish Discus Clownfish BlueTang Pufferfish Koi Axolotl Lionfish".split()], "#efe6cc", "#1f4a5a", 11)


def landchart():
    return _chart("SCALES & TAILS", "WHO LIVES UNDER THE LAMP", ["Leopard Gecko", "Bearded Dragon", "Crested Gecko", "Chameleon", "Tree Frog", "Pacman Frog", "Ball Python", "Tortoise", "Salamander", "Tarantula", "Scorpion", "T. Rex (tiny)"],
                  ["top_" + n for n in "LeopardGecko BeardedDragon CrestedGecko PantherChameleon RedeyedTreeFrog PacmanFrog BallPython HermannsTortoise FireSalamander RedkneeTarantula EmperorScorpion TinyTRex".split()], "#e8e4c0", "#3a5a2a", 12)


def anatomy():
    H, W = 832, 1216
    a = sheet("#f0e8d0", W, H)
    x, y = grid(H, W)
    a = mix(a, "#d8ccac", 0.35 * ((np.abs((x * W / 40) % 1 - 0.5) > 0.48) | (np.abs((y * H / 40) % 1 - 0.5) > 0.48)))
    a = lay(a, tone(cut("c_Goldfish", True), 1.0, 1.05), 0.49, 0.55, w=0.56, shadow=0.2, off=(0.006, 0.01), soft=0.008)
    im = img(a)
    d = ImageDraw.Draw(im)
    ink = "#3a2c24"
    for (px, py), (tx, ty), s, an in (((0.695, 0.475), (0.80, 0.27), "EYE (judges you)", "m"), ((0.60, 0.52), (0.50, 0.23), "MEMORY (3 s)", "m"), ((0.76, 0.555), (0.885, 0.70), "SNACK HOLE", "m"), ((0.505, 0.60), (0.55, 0.87), "MORE SNACKS", "m"),
                                       ((0.45, 0.40), (0.24, 0.25), "SPARE FIN", "m"), ((0.25, 0.52), (0.115, 0.33), "ENGINE", "m"), ((0.40, 0.60), (0.22, 0.84), "ORANGE (all over)", "m"), ((0.665, 0.62), (0.80, 0.87), "FEELINGS", "m")):
        d.line([(px * W, py * H), (tx * W, (ty + (0.028 if ty < 0.5 else -0.028)) * H)], rgb(ink), 4)
        d.ellipse([px * W - 9, py * H - 9, px * W + 9, py * H + 9], rgb("#d8432c"), rgb(ink), 3)
    a = words(arr(im), (0.5, 0.085, "THE GOLDFISH", 92, "#d8562a", dict(track=6)),
              *[(tx, ty, s, 31, ink, dict(name="i700")) for tx, ty, s in ((0.80, 0.27, "EYE (judges you)"), (0.50, 0.23, "MEMORY (3 s)"), (0.875, 0.70, "SNACK HOLE"), (0.55, 0.87, "MORE SNACKS"), (0.24, 0.25, "SPARE FIN"), (0.115, 0.33, "ENGINE"), (0.22, 0.84, "ORANGE (all over)"), (0.80, 0.87, "FEELINGS"))])
    return paper(rim(a, 5, "#d8562a", 22), 13, 0.02, worn=0.4)


def eyechart():
    W, H = 640, 960
    a = sheet("#fbfaf4", W, H)
    rows = []
    y = 0.13
    for s, z in (("E", 190), ("F I", 130), ("S H Y", 96), ("O U R B", 74), ("U T T I S", 56), ("H O W I N G", 43)):
        rows.append((0.5, y, s, z, "#16181c", dict(name="i800")))
        y += z / H * 0.60 + 0.052
    a = words(a, *rows)
    for i in range(6):  # the last line is fish
        a = lay(a, sil(cut("side_Goldfish", True, i in (1, 4)), "#16181c"), 0.20 + 0.12 * i, 0.835, w=0.075)
    a = words(a, (0.5, 0.925, "IF YOU CAN SEE BUBBLES, PLEASE SURFACE", 21, "#c83a2c", dict(name="i700", fit=0.84)))
    return paper(rim(a, 6, "#28384a", 14), 14, 0.012)


def brush():
    a = rays(sheet("#6fd0d8"), 0.5, 0.5, 20, "#86dce2")
    a = lay(a, outline(flat(cut("c_HumanTeethPacu", True), 8, 1.2), 11, "#ffffff"), 0.46, 0.47, w=0.80)
    im = img(a)
    d = ImageDraw.Draw(im)
    def T(px, py):
        t = -0.42
        return ((0.845 * PW + px * math.cos(t) - py * math.sin(t)), (0.545 * PH + px * math.sin(t) + py * math.cos(t)))
    for o, c in ((9, "#ffffff"), (0, "#e8432e")):
        d.line([T(-60, 0), T(330, 0)], rgb(c), 44 + 2 * o)
        d.ellipse([T(-60, 0)[0] - 22 - o, T(-60, 0)[1] - 22 - o, T(-60, 0)[0] + 22 + o, T(-60, 0)[1] + 22 + o], rgb(c))
    for i in range(7):
        d.line([T(-56 + 19 * i, -20), T(-56 + 19 * i, -66)], rgb("#ffffff" if i % 2 else "#28a0b0"), 17)
    rng = np.random.default_rng(4)
    for _ in range(34):
        X, Y, r = rng.uniform(0.80, 0.97) * PW, rng.uniform(0.34, 0.50) * PH, rng.uniform(5, 20)
        d.ellipse([X - r, Y - r, X + r, Y + r], None, rgb("#ffffff"), 5)
    a = band(arr(im), 0.80, 1, "#ffffff", 0.004, 20)
    a = words(a, (0.5, 0.10, "TWICE A DAY!", 150, "#ffffff", dict(edge="#1a7a88", ew=9, fit=0.88, bend=0.035)), (0.5, 0.215, "EVEN IF THEY ARE NOT YOUR TEETH", 40, "#0f5a68", dict(name="i800", fit=0.84)), (0.5, 0.875, "DR. MOLAR", 110, "#e8432e", dict(fit=0.7)), (0.5, 0.95, "MARINA PLAZA · NO REFUNDS ON GOLD", 34, "#1a7a88", dict(name="i700", fit=0.80)))
    return paper(a, 15, 0.015)


def evolution():
    H, W = 640, 1664
    a = sheet("#efe4c8", W, H)
    a = band(a, 0.70, 0.712, "#6a4a30")
    for n, x, w, y in (("c_Goldfish", 0.085, 0.115, 0.60), ("c_AtlanticMudskipper", 0.245, 0.15, 0.645), ("c_FirebelliedNewt", 0.42, 0.16, 0.665), ("c_TinyTRex", 0.585, 0.15, 0.545), ("n_Dave", 0.74, 0.085, 0.485), ("h_7", 0.895, 0.155, 0.45)):
        im = cut(n, True)
        a = lay(a, tone(im, 0.9), x, 0.70 - 0.5 * w * W * im.height / im.width / H, w=w, shadow=0.15, off=(0.004, 0.01), soft=0.004)
    a = words(a, *[(x, 0.765, s, 27, "#6a4a30", dict(name="i700")) for x, s in ((0.085, "3 seconds ago"), (0.245, "a bit later"), (0.42, "lunch"), (0.585, "overdid it"), (0.74, "last summer"), (0.895, "PEAK"))], (0.5, 0.895, "PROGRESS", 90, "#a8432c", dict(track=30)))
    return paper(rim(a, 5, "#a8432c", 18), 16, 0.025, worn=0.6)


def dive():
    a = sheet("#f8c820")
    a = band(a, 0.0, 0.16, "#16181c")
    a = words(a, (0.5, 0.075, "DIVE SAFELY", 120, "#f8c820", dict(fit=0.86)))
    for i, (n, t, s) in enumerate((("h_6", "1. BREATHE", "Air is best."), ("h_1", "2. LOOK COOL", "Nobody knows why."), ("h_5", "3. DO NOT SCARE", "the other divers"), ("h_3", "4. DO NOT RUST", "(robots only)"))):
        X, Y = 0.27 + 0.46 * (i % 2), 0.345 + 0.375 * (i // 2)
        a = disc(a, X, Y, 0.185, "#28a0c0")
        im = cut(n, True)
        im = im.crop((0, 0, im.width, int(im.height * 0.62)))
        b = lay(a, outline(flat(im, 7, 1.15), 5, "#16181c"), X, Y + 0.012, h=0.245)
        x, y = grid(PH, PW)
        k = step(0.188, 0.184, np.hypot(x - X, (y - Y) * PH / PW)) + (y < Y) * 1.0
        k = np.clip(k, 0, 1)[..., None]
        a = b * k + a * (1 - k)
        a = words(a, (X, Y + 0.165, t, 41, "#16181c", dict(fit=0.43)), (X, Y + 0.197, s, 25, "#16181c", dict(name="i600")))
    return paper(rim(a, 14, "#16181c"), 17, 0.018)


def cycle():
    S = 896
    a = sheet("#e4efe4", S, S)
    im = img(a)
    d = ImageDraw.Draw(im)
    for i in range(3):
        t0 = -90 + 120 * i + 28
        d.arc([190, 230, 706, 746], t0 if i != 1 else t0 + 14, t0 + 64, rgb("#2a8a6a"), 26)
        t = math.radians(t0 + (66 if i != 1 else 68))
        X, Y = 448 + 245 * math.cos(t), 488 + 245 * math.sin(t)
        n = t + math.pi / 2
        d.polygon([(X + 44 * math.cos(n), Y + 44 * math.sin(n)), (X + 40 * math.cos(n + 2.2), Y + 40 * math.sin(n + 2.2)), (X + 40 * math.cos(n - 2.2), Y + 40 * math.sin(n - 2.2))], rgb("#2a8a6a"))
    a = arr(im)
    a = lay(a, flat(cut("c_Goldfish", True), 7, 1.15), 0.5, 0.285, w=0.27)
    a = lay(a, flat(cut("h_7", True), 7, 1.1), 0.235, 0.675, w=0.26)
    im = img(a)
    d = ImageDraw.Draw(im)
    for px, py, r in ((0.77, 0.66, 40), (0.72, 0.70, 34), (0.82, 0.70, 36), (0.77, 0.61, 27), (0.77, 0.572, 14)):
        d.ellipse([px * S - r, py * S - r * 0.7, px * S + r, py * S + r * 0.7], rgb("#7a5a34"), rgb("#4a3420"), 4)
    a = words(arr(im), (0.5, 0.075, "THE CIRCLE OF LIFE", 78, "#1a5a4a", dict(fit=0.88)), (0.5, 0.385, "FISH EATS", 34, "#1a5a4a"), (0.775, 0.765, "FISH... YOU KNOW", 32, "#1a5a4a", dict(fit=0.36)), (0.235, 0.905, "YOU CLEAN", 34, "#1a5a4a"), (0.5, 0.545, "FOREVER", 60, "#d8562a"))
    return paper(rim(a, 6, "#1a5a4a", 18), 18, 0.02, worn=0.3)


def blueprint():
    H, W = 832, 1216
    a = sheet("#1a4a8a", W, H) * (1 + 0.05 * noise(H, W, 200, 3))[..., None]
    x, y = grid(H, W)
    a = mix(a, "#6a9ad0", 0.35 * ((x * W % 32 < 1.6) | (y * H % 32 < 1.6)))
    a = mix(a, "#8ab8e8", 0.35 * ((x * W % 160 < 2.6) | (y * H % 160 < 2.6)))
    a = lay(a, sketch(cut("c_LeviathanGuppy", True), "#eaf4ff"), 0.46, 0.46, w=0.70)
    a = lay(a, sketch(cut("o_Submarine", True), "#eaf4ff"), 0.86, 0.80, w=0.16)
    a = lay(a, sketch(cut("n_Kraken", True), "#eaf4ff"), 0.10, 0.80, w=0.10)
    im = img(a)
    d = ImageDraw.Draw(im)
    c = rgb("#eaf4ff")
    d.line([(0.11 * W, 0.70 * H), (0.81 * W, 0.70 * H)], c, 3)
    for px in (0.11, 0.81):
        d.line([(px * W, 0.67 * H), (px * W, 0.73 * H)], c, 3)
    for (px, py), (tx, ty) in (((0.70, 0.42), (0.80, 0.24)), ((0.45, 0.40), (0.38, 0.22)), ((0.17, 0.42), (0.075, 0.30))):
        d.line([(px * W, py * H), (tx * W, ty * H)], c, 3)
        d.ellipse([px * W - 7, py * H - 7, px * W + 7, py * H + 7], None, c, 3)
    d.rectangle([0.28 * W, 0.78 * H, 0.70 * W, 0.94 * H], None, c, 4)
    d.line([(0.28 * W, 0.86 * H), (0.70 * W, 0.86 * H)], c, 3)
    a = words(arr(im), (0.5, 0.085, "PROJECT: BIGGER GUPPY", 70, "#ffffff", dict(track=4)), (0.80, 0.205, "LASER? (ask Mum)", 27, "#eaf4ff", dict(name="i600")), (0.38, 0.185, "SNACK TANK 4000 l", 27, "#eaf4ff", dict(name="i600")), (0.09, 0.265, "PROPELLER", 25, "#eaf4ff", dict(name="i600")),
              (0.46, 0.735, "40 m (approx.)", 27, "#eaf4ff", dict(name="i600")), (0.49, 0.82, "DR. KRAKEN  ·  TOP SECRET", 30, "#ffffff", dict(name="i700")), (0.49, 0.90, "REV. 17  ·  IT BIT ME AGAIN", 27, "#eaf4ff", dict(name="i600")))
    return paper(rim(a, 5, "#eaf4ff", 20), 19, 0.02, fold=True)


# ---------------------------------------------------------------- hung up with a wink
def hang():
    a = ramp(PH, PW, [(0, "#8ac8b8"), (1, "#3a7a6a")])
    a = mix(a, "#d8f0c8", 0.5 * step(0.2, 1.3, noise(PH, PW, 170, 3, 3)))
    im = img(a)
    d = ImageDraw.Draw(im)
    d.line(_px([(-0.05, 0.17), (0.3, 0.14), (0.6, 0.165), (1.05, 0.12)]), rgb("#3a2618"), 52, "curve")
    d.line(_px([(-0.05, 0.163), (0.3, 0.133), (0.6, 0.158), (1.05, 0.113)]), rgb("#7a5636"), 30, "curve")
    for px, py, s in ((0.12, 0.13, 1), (0.86, 0.10, -1), (0.70, 0.17, 1)):
        X, Y = px * PW, py * PH
        d.polygon([(X, Y), (X + s * 60, Y - 60), (X + s * 150, Y - 50), (X + s * 80, Y + 10)], rgb("#4a9a4a"))
    a = lay(arr(im), tone(cut("gecko_hang", True), 1.05, 1.1), 0.5, 0.455, h=0.62, shadow=0.25, off=(0.03, 0.02))
    a = words(a, (0.5, 0.845, "HANG IN THERE", 120, "#ffffff", dict(edge="#1a4a40", ew=8, fit=0.88)), (0.5, 0.932, "(your toes are sticky)", 40, "#eafce0", dict(name="i700")))
    return paper(a, 20, 0.02)


def _px(p):
    return [(int(x * PW), int(y * PH)) for x, y in _spline(p, 40)]


def teamwork():
    H, W = 832, 1024
    b = ramp(H, W, [(0, "#4a6a9a"), (0.5, "#f0a868"), (0.7, "#8a5a5a"), (1, "#3a2a34")])
    b = mix(b, "#ffe0a8", 0.4 * step(0.2, 1.2, noise(H, W, 200, 6, 4, (0.4, 1.8))))
    for n, x, y, h in (("h_2", 0.23, 0.43, 0.46), ("h_9", 0.80, 0.42, 0.50), ("h_10", 0.62, 0.42, 0.47), ("h_1", 0.42, 0.42, 0.48)):
        b = lay(b, tone(cut(n, True), 0.9, 0.9), x, y, h=h, shadow=0.3)
    b = lay(b, tone(cut("o_FilterCanister", True, False, 12), 1.0, 0.95), 0.52, 0.585, h=0.25, shadow=0.4)
    a = sheet("#0e0e12", W, H)
    x, y = grid(H, W)
    k = ((x > 0.09) & (x < 0.91) & (y > 0.08) & (y < 0.70))[..., None]
    a = np.where(k, b, a)
    a = rim(a, 0, "#ffffff")
    im = img(a)
    ImageDraw.Draw(im).rectangle([0.09 * W - 7, 0.08 * H - 7, 0.91 * W + 7, 0.70 * H + 7], None, rgb("#d8d0c0"), 4)
    a = words(arr(im), (0.5, 0.79, "TEAMWORK", 92, "#f4ead0", dict(track=26)), (0.5, 0.885, "Because it takes four of us to break one filter.", 33, "#c8c0b0", dict(name="i500", fit=0.86)))
    return paper(a, 21, 0.01)


def fins():
    W, H = 640, 800
    a = sheet("#f4f8f8", W, H)
    a = band(a, 0.0, 0.20, "#1a6aa8")
    a = band(a, 0.80, 1.0, "#1a6aa8")
    im = img(a)
    d = ImageDraw.Draw(im)
    d.rectangle([0.60 * W, 0.27 * H, 0.70 * W, 0.33 * H], rgb("#28384a"))
    d.line([(0.65 * W, 0.30 * H), (0.40 * W, 0.30 * H), (0.40 * W, 0.37 * H)], rgb("#28384a"), 36, "curve")
    for i in range(3):
        d.line([((0.375 + 0.025 * i) * W, 0.40 * H), ((0.375 + 0.025 * i) * W, 0.50 * H)], rgb("#48b0e0"), 9)
    a = lay(arr(im), outline(flat(cut("c_Clownfish", True), 7, 1.2), 6, "#28384a"), 0.47, 0.60, w=0.58)
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(2)
    for _ in range(22):
        X, Y, r = rng.uniform(0.20, 0.62) * W, rng.uniform(0.47, 0.60) * H, rng.uniform(7, 24)
        d.ellipse([X - r, Y - r, X + r, Y + r], rgb("#eaf8ff"), rgb("#48b0e0"), 4)
    a = words(arr(im), (0.5, 0.10, "WASH YOUR FINS", 92, "#ffffff", dict(fit=0.86)), (0.5, 0.90, "ALL OF THEM", 70, "#ffe060", dict(track=6)))
    return paper(rim(a, 8, "#ffffff", 10), 22, 0.008)


def lost():
    W, H = 640, 832
    a = sheet("#f8f4e4", W, H)
    a = words(a, (0.5, 0.115, "LOST FISH", 130, "#c8281c", dict(fit=0.88)))
    im = img(a)
    ImageDraw.Draw(im).rectangle([0.12 * W, 0.215 * H, 0.88 * W, 0.60 * H], rgb("#a8c8c8"), rgb("#28282c"), 4)
    a = lay(arr(im), tone(cut("c_Goldfish", True, True), 0.75, 1.05), 0.5, 0.41, w=0.62)
    a = words(a, (0.5, 0.665, "Orange. Answers to “Blub”.", 40, "#1c1c20", dict(name="i700", fit=0.84)), (0.5, 0.725, "Last seen: in the tank.", 34, "#1c1c20", dict(name="i500")), (0.5, 0.775, "Then: not in the tank.", 34, "#1c1c20", dict(name="i500")))
    im = img(a)
    d = ImageDraw.Draw(im)
    for i in range(9):  # strips to tear off, some are gone
        x0 = i * W / 9
        if i in (2, 5, 6):
            d.rectangle([x0 + 2, 0.855 * H, x0 + W / 9 - 2, H], rgb("#8a6a48"))
            continue
        d.line([(x0, 0.85 * H), (x0, H)], rgb("#a8a090"), 3)
        text(im, (x0 + W / 18, 0.925 * H), "555-BLUB", 21, "#1c1c20", name="i600", turn=90)
    d.line([(0, 0.85 * H), (W, 0.85 * H)], rgb("#a8a090"), 3)
    return paper(arr(im), 23, 0.02, fold=True, worn=0.3)


def farm():
    H, W = 832, 960
    a = ramp(H, W, [(0, "#f4a83c"), (0.5, "#fbe098"), (0.52, "#7ab04a"), (1, "#4a8a3a")])
    x, y = grid(H, W)
    a = np.where((y < 0.52)[..., None], rays(a, 0.5, 0.52, 24, "#f8c468", 0.7), a)
    for i in range(9):
        a = mix(a, "#3a7a3a", step(0.018, 0.012, np.abs((x - 0.5) / np.maximum(y - 0.46, 0.02) - (i - 4) * 0.55)) * (y > 0.53) * 0.8)
    a = lay(a, outline(flat((lambda q: q.crop((0, 0, q.width, int(q.height * 0.52))))(cut("n_Farmer", True)), 7, 1.15), 7, "#3a2418"), 0.29, 0.525, w=0.46)
    a = lay(a, outline(flat(cut("side_Koi", True, False, 10), 7, 1.2), 6, "#3a2418"), 0.70, 0.53, w=0.42)
    a = lay(a, outline(flat(cut("side_Goldfish", True, False, 22), 7, 1.2), 6, "#3a2418"), 0.74, 0.38, w=0.26)
    a = band(a, 0.70, 0.93, "#c83a28")
    a = band(a, 0.715, 0.915, "#d84a30")
    a = words(a, (0.5, 0.105, "BIGFIN FARM", 130, "#c8281c", dict(edge="#fff4d0", ew=9, fit=0.84, bend=0.035)), (0.5, 0.79, "FREE-RANGE FISH", 96, "#fff4d0", dict(fit=0.88)), (0.5, 0.88, "HAPPY · WET · SLIGHTLY MUDDY", 36, "#ffe090", dict(name="i800", fit=0.80)))
    return paper(rim(rim(a, 16, "#fff4d0"), 5, "#3a2418", 16), 24, 0.03, worn=0.8)


def enamel():
    H = W = 896
    a = sheet("#1c4a7a", W, H)
    a = rim(a, 12, "#f8f0d8", 26)
    a = disc(a, 0.5, 0.47, 0.285, "#f8f0d8")
    a = disc(a, 0.5, 0.47, 0.268, "#58b0c8")
    a = lay(a, flat(cut("c_Goldfish", True), 8, 1.2), 0.48, 0.48, w=0.44)
    im = img(a)
    d = ImageDraw.Draw(im)
    for px, py, r in ((0.70, 0.40, 14), (0.735, 0.34, 20), (0.70, 0.28, 11), (0.76, 0.25, 9)):
        d.ellipse([px * W - r, py * H - r, px * W + r, py * H + r], None, rgb("#f8f0d8"), 6)
    a = words(arr(im), (0.5, 0.105, "BARNABY'S BUBBLES", 100, "#f8f0d8", dict(fit=0.86, bend=0.03)), (0.5, 0.845, "SINCE 1974", 80, "#f8d050", dict(track=8)), (0.5, 0.925, "STILL NOT QUITE CLEAN", 34, "#f8f0d8", dict(name="i700", track=3)))
    x, y = grid(H, W)
    a = a * (1 + 0.16 * step(0.25, 0.0, np.abs(x + y * 0.6 - 0.75)) * 0.6)[..., None]
    n = noise(H, W, 26, 31, 3)
    e = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y))
    k = step(1.75, 1.95, n + 1.4 * step(0.07, 0.0, e))  # chipped at the edge
    a = mix(a, "#8a4a28", k)
    return mix(a, "#2a1c18", step(2.1, 2.3, n + 1.4 * step(0.07, 0.0, e)))


def menu():
    a = sheet("#22302c") * (1 + 0.10 * noise(PH, PW, 150, 5, 4))[..., None]
    a = mix(a, "#5a6a64", 0.18 * step(0, 1.5, noise(PH, PW, 260, 6, 3, (0.5, 2))))
    a = lay(a, sketch(cut("koi_top", True), "#f0c8b8"), 0.5, 0.235, w=0.62)
    rows = [("MAGURO?", "not today"), ("SALMON", "he left"), ("EEL", "on holiday"), ("SHRIMP", "is the waiter"), ("CUCUMBER", "YES"), ("MORE CUCUMBER", "YES!")]
    w = [(0.5, 0.085, "TODAY'S MENU", 100, "#f4f0e0", dict(fit=0.84))]
    for i, (n, p) in enumerate(rows):
        c = "#f4f0e0" if i < 4 else "#a8e08a"
        w += [(0.10, 0.40 + 0.082 * i, n, 48, c, dict(anchor="lm")), (0.90, 0.40 + 0.082 * i, p, 40, "#f8d878" if i < 4 else c, dict(anchor="rm"))]
    w += [(0.5, 0.93, "THE FISH TANK IS NOT THE MENU", 34, "#f0a090", dict(name="i700", fit=0.82))]
    b = words(a, *w)
    dust = 0.72 + 0.28 * step(-0.9, 0.5, np.random.default_rng(3).normal(size=(PH, PW)))
    a = a + (b - a) * dust[..., None]
    im = img(a)
    d = ImageDraw.Draw(im)
    for i in range(4):
        y = (0.40 + 0.082 * i) * PH
        d.line(_spline([(0.09 * PW, y + 5), (0.25 * PW, y - 5), (0.44 * PW, y + 4)], 20), rgb("#e88a78"), 6)
    return arr(im)


def carp():
    """Three koi climbing a waterfall, printed from wood blocks."""
    W, H = 640, 1280
    a = ramp(H, W, [(0, "#e4d8b8"), (1, "#d8c8a0")])
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(5)
    for i in range(30):
        x0 = W * (0.08 + 0.029 * i)
        q = [(x0 + 12 * math.sin(t * 5 + i * 0.5), H * t) for t in np.linspace(0, 0.86, 26)]
        d.line(q, rgb(("#3a6a94", "#5a8ab0", "#eae4cc", "#2a5078")[i % 4]), 16, "curve")
    a = arr(im)
    for t, x, y, w in ((74, 0.34, 0.70, 0.36), (98, 0.66, 0.45, 0.36), (80, 0.36, 0.23, 0.31)):
        a = lay(a, outline(flat(cut("koi_top", True, False, t), 6, 1.1), 5, "#1c2c48"), x, y, w=w)
    im = img(a)
    d = ImageDraw.Draw(im)
    for r, c in ((74, "#1c2c48"), (68, "#f4f0e0")):
        for i in range(9):
            X, Y = W * (0.0 + 0.125 * i), H * (0.90 + 0.02 * math.sin(i * 2.1))
            d.ellipse([X - r, Y - r, X + r, Y + r], rgb(c))
    for i in range(9):
        X, Y = W * (0.0 + 0.125 * i), H * (0.90 + 0.02 * math.sin(i * 2.1))
        d.arc([X - 42, Y - 42, X + 42, Y + 42], 150, 350, rgb("#5a8ab0"), 7)
    d.rectangle([0, H * 0.925, W, H], rgb("#2a5078"))
    for k in range(3):
        d.line(_spline([(0, H * (0.945 + 0.018 * k)), (W * 0.3, H * (0.938 + 0.018 * k)), (W * 0.6, H * (0.95 + 0.018 * k)), (W, H * (0.94 + 0.018 * k))], 40), rgb("#eae4cc"), 6)
    d.rectangle([W * 0.83, H * 0.04, W * 0.94, H * 0.155], rgb("#c0442e"))
    for i, c in enumerate("登鯉"):
        text(im, (W * 0.885, H * (0.075 + 0.045 * i)), c, 50, "#f4ecd8", name="kanji")
    fib = nd.gaussian_filter(np.random.default_rng(2).normal(size=(H, W)), (0.6, 20))
    return paper(arr(im) * (1 + fib * 0.3)[..., None], 25, 0.02)


def chart_map():
    """The bay as an old sailor saw it."""
    H, W = 1024, 1408
    x, y = grid(H, W)
    land = noise(H, W, 330, 77, 5) * 0.55 + (0.62 - y) * -2.6 * 0 + (0.36 - y) * 3.0 + 0.5 * np.exp(-((x - 0.80) ** 2 / 0.006 + (y - 0.66) ** 2 / 0.010)) * 2.4 + 0.5 * np.exp(-((x - 0.20) ** 2 / 0.003 + (y - 0.70) ** 2 / 0.004)) * 2.2
    a = np.tile(hexc("#dcc898"), (H, W, 1)) * (1 + 0.07 * noise(H, W, 180, 3, 4))[..., None]
    a = mix(a, "#a8c0a8", 0.55 * step(0.02, -0.02, land))
    for i in range(1, 6):
        a = mix(a, "#5a7a78", 0.55 * step(0.018, 0.006, np.abs(land + 0.13 * i)))
    a = mix(a, "#c8a868", 0.5 * step(0.0, 0.5, land))
    a = mix(a, "#4a3020", step(0.030, 0.012, np.abs(land)))
    im = img(a)
    d = ImageDraw.Draw(im)
    ink = rgb("#4a3020")
    cx, cy, R = 0.50 * W, 0.70 * H, 112
    for i in range(32):
        t = i * math.pi / 16
        d.line([(cx, cy), (cx + 1500 * math.cos(t), cy + 1500 * math.sin(t))], rgb("#b89c70"), 1)
    d.ellipse([cx - R, cy - R, cx + R, cy + R], rgb("#e8d8a8"), ink, 5)
    for i in range(16):
        t = i * math.pi / 8 - math.pi / 2
        r = R * (1.30 if i % 4 == 0 else 0.95 if i % 2 == 0 else 0.6)
        for s, c in ((1, "#4a3020"), (-1, "#c8432c" if i % 4 == 0 else "#e8d8a8")):
            d.polygon([(cx, cy), (cx + r * math.cos(t), cy + r * math.sin(t)), (cx + R * 0.22 * math.cos(t + s * 0.4), cy + R * 0.22 * math.sin(t + s * 0.4))], rgb(c), ink)
    rt = _spline([(0.62, 0.40), (0.68, 0.55), (0.60, 0.88), (0.36, 0.90), (0.24, 0.80)], 34)
    for i in range(0, 33, 2):
        d.line([(rt[i][0] * W, rt[i][1] * H), (rt[i + 1][0] * W, rt[i + 1][1] * H)], rgb("#b8301c"), 8)
    X, Y = 0.215 * W, 0.715 * H
    d.line([(X - 24, Y - 24), (X + 24, Y + 24)], rgb("#b8301c"), 13)
    d.line([(X + 24, Y - 24), (X - 24, Y + 24)], rgb("#b8301c"), 13)
    a = lay(arr(im), sketch(cut("o_PirateShip", True), "#4a3020"), 0.70, 0.86, w=0.13)
    a = lay(a, sketch(cut("c_LochMess", True, True), "#4a3020"), 0.10, 0.52, w=0.13)
    a = lay(a, sketch(cut("o_Lighthouse", True), "#4a3020"), 0.665, 0.30, h=0.15)
    a = words(a, (0.36, 0.155, "THE BAY", 84, "#4a3020", dict(track=16)), (0.36, 0.225, "drawn from memory, in the rain", 30, "#6a4a30", dict(name="i500")), (0.10, 0.63, "here be Kevin", 26, "#4a3020", dict(name="i600")), (0.825, 0.60, "NO PARKING", 26, "#4a3020", dict(name="i700", turn=-10)),
              (0.24, 0.645, "the good sponge", 25, "#b8301c", dict(name="i700")), (0.81, 0.15, "town", 30, "#4a3020", dict(name="i600")))
    return paper(rim(rim(a, 6, "#4a3020", 22), 3, "#4a3020", 34), 26, 0.04, fold=True, worn=1.2)


def whale():
    S = 1024
    x, y = grid(S, S)
    a = ramp(S, S, [(0, "#0c1a3a"), (1, "#1c3a62")])
    a = mix(a, "#4a5a9a", 0.4 * step(0, 1.4, noise(S, S, 220, 3, 4)))
    im = img(a)
    d = ImageDraw.Draw(im)
    rng = np.random.default_rng(6)
    for _ in range(420):
        X, Y, r = rng.uniform(0, S), rng.uniform(0, S), rng.choice([1.2, 1.8, 2.6], p=[0.6, 0.3, 0.1])
        d.ellipse([X - r, Y - r, X + r, Y + r], rgb(rng.choice(["#ffffff", "#c8d8ff", "#ffe8c0"])))
    P = [(0.12, 0.46), (0.17, 0.36), (0.30, 0.29), (0.46, 0.27), (0.62, 0.33), (0.74, 0.43), (0.82, 0.42), (0.90, 0.31), (0.93, 0.46), (0.86, 0.52), (0.76, 0.54), (0.62, 0.62), (0.44, 0.66), (0.26, 0.62), (0.15, 0.55), (0.12, 0.46)]
    Q = [(p * S, q * S) for p, q in P]
    d.line(_spline(Q, 120), rgb("#3a5a94"), 26, "curve")
    d.line(Q, rgb("#e8d8a0"), 4)
    d.line([Q[13], (0.40 * S, 0.80 * S), (0.50 * S, 0.655 * S)], rgb("#e8d8a0"), 4)
    d.line([(0.13 * S, 0.53 * S), (0.24 * S, 0.53 * S), (0.33 * S, 0.50 * S)], rgb("#e8d8a0"), 4)
    for px, py, s in [(p, q, 13) for p, q in P[:-1]] + [(0.40, 0.80, 11), (0.25, 0.43, 22), (0.33, 0.50, 9)]:
        X, Y = px * S, py * S
        d.polygon([(X + (s if i % 2 == 0 else s * 0.38) * math.cos(i * math.pi / 4), Y + (s if i % 2 == 0 else s * 0.38) * math.sin(i * math.pi / 4)) for i in range(8)], rgb("#fffbe0"))
    a = words(arr(im), (0.5, 0.105, "THE GREAT WHALE", 80, "#e8d8a0", dict(track=8, fit=0.84)), (0.5, 0.885, "BEST SEEN WITH THE TANK LIGHTS OFF", 32, "#c8d4f0", dict(name="i600", fit=0.8)))
    return paper(rim(rim(a, 5, "#e8d8a0", 26), 2, "#e8d8a0", 38), 27, 0.015)


# ---------------------------------------------------------------- photographs
def snap(a, sepia=0.8, seed=1, fade=0.3, border="#f4eee0", b=26):
    """An old photograph with a white rim."""
    H, W = a.shape[:2]
    a = blur(a, 1.2)
    g = a @ np.array([0.3, 0.59, 0.11])
    a = a * (1 - sepia) + (np.clip(g[..., None], 0, 1) ** 0.92 * hexc("#ffe8c4") * 1.04) * sepia
    a = a * (1 - fade * 0.4) + fade * 0.22
    x, y = grid(H, W)
    a = a * (1 - 0.35 * step(0.42, 0.85, np.hypot(x - 0.5, y - 0.5)))[..., None]
    a = a * (1 + 0.035 * np.random.default_rng(seed).normal(size=(H, W)))[..., None]
    return rim(a, b, border) if border else a


def goldies():
    """Edna's goldfish through the years."""
    H, W = 832, 1152
    a = sheet("#6a7a58", W, H) * (1 + 0.03 * noise(H, W, 8, 2, 2))[..., None]
    names = [("GOLDIE I", "1961 – 1969"), ("GOLDIE II", "1969 – 1978"), ("GOLDIE III", "1978 – 1978"), ("GOLDIE IV", "1979 – 1994"), ("GOLDIE V", "1994 – 2011"), ("GOLDIE VI", "since 2011")]
    for i, (n, s) in enumerate(names):
        w, h = 300, 262
        p = ramp(h, w, [(0, ("#a8c0c8", "#c8b8a0", "#98b0a0", "#b8c8d0", "#a8c8d8", "#78c8d8")[i]), (0.75, "#d8dcd0"), (0.76, "#a89880"), (1, "#8a7a60")])
        p = lay(p, cut("goldie%d" % i, True), 0.5, 0.54, w=0.74, shadow=0.2)
        p = snap(p, (0.95, 0.8, 0.65, 0.35, 0.12, 0.0)[i], i, 0.3 if i < 4 else 0.1, None)
        X, Y = 62 + (i % 3) * 364, 54 + (i // 3) * 376
        a[Y - 12:Y + h + 86, X - 12:X + w + 12] = hexc("#f4ecd8")
        a[Y:Y + h, X:X + w] = p
        a = words(a, ((X + w / 2) / W, (Y + h + 28) / H, n, 32, "#3a2c24"), ((X + w / 2) / W, (Y + h + 60) / H, s, 25, "#6a5a48", dict(name="i500")))
    return a


def familypic():
    H, W = 768, 960
    a = ramp(H, W, [(0, "#a8c0b0"), (0.7, "#d8d0b0"), (1, "#8a7a5a")])
    a = mix(a, "#7a9a7a", 0.4 * step(0, 1, noise(H, W, 140, 3)))
    a = lay(a, cut("family"), 0.5, 0.52, h=0.98, shadow=0.35, off=(0.015, 0.0))
    return snap(a, 0.15, 3, 0.25)


def opening():
    """Opening day, 1974."""
    H, W = 768, 1024
    a = ramp(H, W, [(0, "#d8e0e0"), (0.3, "#c8c8c0"), (0.84, "#b0a898"), (0.845, "#8a8278"), (1, "#6a6258")])
    im = img(a)
    d = ImageDraw.Draw(im)
    d.rectangle([0.06 * W, 0.12 * H, 0.94 * W, 0.86 * H], rgb("#b89878"))
    for i in range(16):
        y0 = (0.12 + 0.046 * i) * H
        d.line([(0.06 * W, y0), (0.94 * W, y0)], rgb("#a08468"), 3)
    for x0, x1 in ((0.10, 0.36), (0.64, 0.90)):
        d.rectangle([x0 * W, 0.36 * H, x1 * W, 0.74 * H], rgb("#e8e0cc"))
        d.rectangle([(x0 + 0.012) * W, 0.375 * H, (x1 - 0.012) * W, 0.725 * H], rgb("#4a6a70"))
        d.polygon([((x0 + 0.03) * W, 0.72 * H), ((x0 + 0.12) * W, 0.38 * H), ((x0 + 0.16) * W, 0.38 * H), ((x0 + 0.07) * W, 0.72 * H)], rgb("#6a8a90"))
        for k in range(7):
            q0, q1 = x0 - 0.01 + (x1 - x0 + 0.02) * k / 7, x0 - 0.01 + (x1 - x0 + 0.02) * (k + 1) / 7
            d.polygon([(q0 * W, 0.31 * H), (q1 * W, 0.31 * H), (q1 * W, 0.40 * H), (q0 * W, 0.40 * H)], rgb("#c84a38" if k % 2 else "#f4ecd8"))
    d.rectangle([0.41 * W, 0.36 * H, 0.59 * W, 0.86 * H], rgb("#4a3428"))
    d.rectangle([0.12 * W, 0.15 * H, 0.88 * W, 0.28 * H], rgb("#28485a"))
    a = words(arr(im), (0.5, 0.215, "BARNABY'S BUBBLES", 66, "#f4ecd0", dict(fit=0.7)))
    for i, x in enumerate((0.17, 0.28, 0.71, 0.82)):
        a = lay(a, tone(cut(("side_Goldfish", "side_Angelfish", "side_Guppy", "side_Goldfish")[i], True, i % 2 == 1), 0.9, 0.9), x, 0.58 + 0.05 * (i % 2), w=0.085)
    im = img(a)
    d = ImageDraw.Draw(im)
    d.line(_spline([(0.02 * W, 0.66 * H), (0.30 * W, 0.70 * H), (0.70 * W, 0.70 * H), (0.98 * W, 0.66 * H)], 40), rgb("#c83a30"), 11)
    a = lay(arr(im), cut("h_2", True), 0.50, 0.66, h=0.56, shadow=0.35)
    a = lay(a, tone(cut("n_Dave", True), 0.9), 0.24, 0.72, h=0.44, shadow=0.35)
    a = lay(a, tone(cut("n_Tanaka", True), 0.9), 0.77, 0.73, h=0.41, shadow=0.35)
    a = snap(a, 0.92, 5, 0.3)
    return words(a, (0.80, 0.93, "OPENING DAY 1974", 32, "#f4eee0", dict(name="i700")))


def eotm():
    W, H = 640, 800
    a = sheet("#5a3a22", W, H) * (1 + 0.12 * noise(H, W, 60, 4, 4, (0.3, 3)))[..., None]
    p = ramp(500, 480, [(0, "#7ab0c8"), (1, "#c8dce0")])
    p = lay(p, cut("o_FilterCanister", True), 0.5, 0.54, h=0.86, shadow=0.3)
    a[60:560, 80:560] = p
    a = rim(a, 0, "#000000")
    im = img(a)
    d = ImageDraw.Draw(im)
    d.rectangle([74, 54, 566, 566], None, rgb("#e0b84a"), 8)
    d.rectangle([80, 610, 560, 752], rgb("#e0b84a"), rgb("#8a6a20"), 4)
    a = words(arr(im), (0.5, 0.806, "EMPLOYEE OF THE MONTH", 38, "#3a2410", dict(fit=0.70)), (0.5, 0.868, "THE FILTER", 60, "#3a2410"), (0.5, 0.915, "never late · never complains", 23, "#5a3a18", dict(name="i600")))
    return a


# ---------------------------------------------------------------- made at home
def stitch():
    """Cross-stitch: every stitch is drawn."""
    N, M, c = 96, 80, 10
    im = Image.new("RGB", (N, M), rgb("#f2e8d4"))
    d = ImageDraw.Draw(im)
    G = {"A": "010101111101101", "E": "111100110100111", "H": "101101111101101", "I": "111010010010111", "K": "101101110101101", "M": "101111111101101", "N": "110101101101101", "O": "111101101101111", "R": "110101110101101", "S": "111100111001111", "T": "111010010010010", "W": "101101111111101"}
    def word(s, y0, col):
        x0 = (N - (len(s) * 4 - 1)) // 2
        for ch in s:
            if ch in G:
                for i, b in enumerate(G[ch]):
                    if b == "1":
                        d.point((x0 + i % 3, y0 + i // 3), rgb(col))
            x0 += 4 if ch != " " else 3
    def big(s, y0, col):
        x0 = (N - (len(s) * 8 - 2)) // 2
        for ch in s:
            for i, b in enumerate(G[ch]):
                if b == "1":
                    d.rectangle([x0 + i % 3 * 2, y0 + i // 3 * 2, x0 + i % 3 * 2 + 1, y0 + i // 3 * 2 + 1], rgb(col))
            x0 += 8
    big("HOME", 11, "#b83a4a")
    word("IS WHERE THE", 25, "#3a6a7a")
    big("TANK IS", 0, "#b83a4a") if False else None
    x0 = 20
    for ch in "TANK":
        for i, b in enumerate(G[ch]):
            if b == "1":
                d.rectangle([x0 + i % 3 * 2, 33 + i // 3 * 2, x0 + i % 3 * 2 + 1, 33 + i // 3 * 2 + 1], rgb("#b83a4a"))
        x0 += 8
    x0 += 5
    for ch in "IS":
        for i, b in enumerate(G[ch]):
            if b == "1":
                d.rectangle([x0 + i % 3 * 2, 33 + i // 3 * 2, x0 + i % 3 * 2 + 1, 33 + i // 3 * 2 + 1], rgb("#b83a4a"))
        x0 += 8
    f = cut("side_Goldfish", True).resize((30, 21), Image.BOX)
    q = np.asarray(f, float)
    for (fx, flip) in ((33, False),):
        for yy in range(21):
            for xx in range(30):
                if q[yy, xx, 3] > 128:
                    v = (q[yy, xx, :3] / 255 * 5).round() / 5
                    im.putpixel((fx + xx, 49 + yy), rgb(v))
    d = ImageDraw.Draw(im)
    for i in range(N):  # a border of little waves
        if i % 4 in (1, 2):
            for y0 in (3, M - 5):
                im.putpixel((i, y0), rgb("#3a7a9a"))
        else:
            for y0 in (4, M - 4):
                im.putpixel((i, y0), rgb("#3a7a9a"))
    for i in range(5, M - 5):
        for x0 in (3, N - 4):
            if i % 4 < 2:
                im.putpixel((x0, i), rgb("#5a9a5a"))
    for px, py in ((12, 58), (80, 58), (14, 16), (81, 16)):
        for dx, dy, col in ((0, 0, "#f0c840"), (1, 0, "#d85a7a"), (-1, 0, "#d85a7a"), (0, 1, "#d85a7a"), (0, -1, "#d85a7a"), (0, 2, "#5a9a5a"), (0, 3, "#5a9a5a"), (1, 3, "#5a9a5a")):
            im.putpixel((px + dx, py + dy), rgb(col))
    a = np.asarray(im, float) / 255
    out = np.repeat(np.repeat(np.tile(hexc("#eee2cc"), (M, N, 1)), c, 0), c, 1)
    H, W = out.shape[:2]
    y, x = np.mgrid[0:H, 0:W]
    out *= (1 - 0.10 * ((x % c < 1.6) | (y % c < 1.6)))[..., None]
    u, v = (x % c) / c - 0.45, (y % c) / c - 0.45
    k = np.repeat(np.repeat(np.abs(a - hexc("#f2e8d4")).sum(-1) > 0.05, c, 0), c, 1)
    full_ = np.repeat(np.repeat(a, c, 0), c, 1)
    s1, s2 = np.abs(u - v) < 0.24, np.abs(u + v) < 0.24
    out = np.where((k & s1)[..., None], full_ * 0.80, out)
    return np.where((k & s2)[..., None], full_ * (1.05 - 0.5 * np.abs(u + v))[..., None], out)


def crayon():
    """By somebody who is five."""
    H, W = 640, 832
    a = sheet("#fbf8ee", W, H)
    rng = np.random.default_rng(14)
    def scribble(a, mask, col, ang, seed, dens=0.62):
        x, y = np.mgrid[0:W, 0:H][0].T, np.mgrid[0:W, 0:H][1].T
        u = x * math.cos(ang) + y * math.sin(ang) + 9 * noise(H, W, 70, seed, 2)
        k = mask * step(0.95, 0.35, np.abs(np.sin(u * 0.34)) / dens) * (0.55 + 0.45 * step(-0.5, 0.4, np.random.default_rng(seed).normal(size=(H, W))))
        return a * (1 - 0.88 * k[..., None]) + a * hexc(col) * 0.88 * k[..., None]
    def shape(pts):
        im = Image.new("L", (W, H))
        ImageDraw.Draw(im).polygon([(p * W + rng.normal(0, 2), q * H + rng.normal(0, 2)) for p, q in pts], 255)
        return np.asarray(im, float) / 255
    def oval(cx, cy, rx, ry, n=26):
        return [(cx + rx * math.cos(t) * (1 + rng.normal(0, 0.03)), cy + ry * math.sin(t) * (1 + rng.normal(0, 0.03))) for t in np.linspace(0, 2 * math.pi, n)]
    def line(a, pts, col, w=9):
        im = Image.new("L", (W, H))
        P = _spline([(p * W, q * H) for p, q in pts], 60) if len(pts) > 2 else [(p * W, q * H) for p, q in pts]
        ImageDraw.Draw(im).line([(p[0] + rng.normal(0, 1.4), p[1] + rng.normal(0, 1.4)) for p in P], 255, w, "curve")
        k = blur(np.asarray(im, float) / 255, 0.8) * (0.60 + 0.40 * step(-0.6, 0.2, np.random.default_rng(w).normal(size=(H, W))))
        return a * (1 - 0.92 * k[..., None]) + a * hexc(col) * 0.92 * k[..., None]
    x, y = grid(H, W)
    a = scribble(a, step(0.52, 0.54, y + 0.02 * np.sin(x * 12)) * 1.0, "#3a9ae0", 0.15, 1)
    a = scribble(a, shape(oval(0.88, 0.14, 0.09, 0.12)), "#ffc820", 0.8, 2, 0.9)
    for i in range(9):
        t = math.pi * (0.45 + 0.13 * i)
        a = line(a, [(0.88 + 0.11 * math.cos(t), 0.14 + 0.15 * math.sin(t)), (0.88 + 0.17 * math.cos(t), 0.14 + 0.22 * math.sin(t))], "#ffb010", 8)
    a = scribble(a, shape(oval(0.62, 0.68, 0.17, 0.15)), "#ff8a20", 1.1, 3, 0.95)
    a = scribble(a, shape([(0.47, 0.68), (0.36, 0.56), (0.37, 0.80)]), "#ff6a20", 1.6, 4, 0.95)
    a = line(a, oval(0.62, 0.68, 0.17, 0.15), "#c84a10", 8)
    a = line(a, [(0.47, 0.68), (0.36, 0.56), (0.37, 0.80), (0.47, 0.68)], "#c84a10", 8)
    a = line(a, oval(0.70, 0.62, 0.032, 0.042, 14), "#202020", 7)
    a = line(a, oval(0.708, 0.625, 0.008, 0.012, 8), "#202020", 8)
    a = line(a, [(0.70, 0.75), (0.74, 0.77), (0.77, 0.72)], "#c82020", 7)
    for px, col, s in ((0.13, "#d83a8a", 1.0), (0.25, "#3a7ad8", 0.8)):  # mum and me
        top = 0.30 if s == 1 else 0.38
        a = line(a, oval(px, top, 0.045 * s, 0.06 * s, 16), "#202020", 7)
        a = line(a, [(px, top + 0.06 * s), (px, top + 0.20 * s)], col, 12)
        a = line(a, [(px - 0.05, top + 0.09), (px, top + 0.12 * s), (px + 0.05, top + 0.09)], col, 8)
        a = line(a, [(px - 0.035, top + 0.29 * s), (px, top + 0.20 * s), (px + 0.035, top + 0.29 * s)], col, 8)
        a = line(a, [(px - 0.02, top + 0.02), (px, top + 0.035), (px + 0.02, top + 0.02)], "#c82020", 5)
        for sx in (-0.015, 0.015):
            a = line(a, oval(px + sx, top - 0.01, 0.003, 0.004, 6), "#202020", 7)
    im = img(a)
    for i, ch in enumerate("MY FISH BOB"):
        text(im, ((0.20 + 0.052 * i) * W, (0.115 + rng.uniform(-0.015, 0.015)) * H), ch, 66 + rng.integers(-8, 8), ["#d83a3a", "#3a7ad8", "#3aa84a", "#e88a20", "#9a4ac8"][i % 5], turn=float(rng.uniform(-10, 10)))
    return paper(arr(im), 28, 0.015, fold=False)


ALL = dict(harbour=(harbour, 416, 576), zoo=(zoo, 416, 576), bay=(bay, 416, 576), splash=(splash, 416, 576), surf=(surf, 416, 576), jazz=(jazz, 416, 576), metal=(metal, 416, 576), bmovie=(bmovie, 416, 576),
           fishchart=(fishchart, 448, 620), landchart=(landchart, 448, 620), anatomy=(anatomy, 608, 416), eyechart=(eyechart, 320, 480), brush=(brush, 416, 576), evolution=(evolution, 832, 320), dive=(dive, 416, 576),
           cycle=(cycle, 448, 448), blueprint=(blueprint, 608, 416), hang=(hang, 416, 576), teamwork=(teamwork, 512, 416), fins=(fins, 320, 400), lost=(lost, 320, 416), farm=(farm, 480, 416), enamel=(enamel, 448, 448),
           menu=(menu, 416, 576), carp=(carp, 320, 640), map=(chart_map, 704, 512), whale=(whale, 512, 512), goldies=(goldies, 576, 416), family=(familypic, 480, 384), opening=(opening, 512, 384), eotm=(eotm, 320, 400),
           stitch=(stitch, 480, 400), crayon=(crayon, 416, 320))

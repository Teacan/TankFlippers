"""The rugs: drawn flat, woven afterwards. Same sheet as the pictures (make.py)."""
import math
import numpy as np
from PIL import Image, ImageDraw
from paint import *


def weave(a, seed=1, knot=5, fade=0.05):
    """Threads: the picture in knots, every row a little lighter or darker, worn where people walk."""
    h, w = a.shape[:2]
    small = np.asarray(img(a).resize((w // knot, h // knot), Image.BOX), float) / 255
    rng = np.random.default_rng(seed)
    small *= 1 + rng.normal(0, 0.035, small.shape[:2])[..., None]
    b = np.asarray(Image.fromarray((np.clip(small, 0, 1) * 255).astype(np.uint8)).resize((w, h), Image.NEAREST), float) / 255
    y, x = np.mgrid[0:h, 0:w]
    row = 1 - 0.13 * (np.abs(((y % knot) / knot) * 2 - 1) ** 2) - 0.07 * (np.abs((((x + (y // knot) % 2 * knot / 2) % knot) / knot) * 2 - 1) ** 2)
    b = b * row[..., None]
    n = noise(h, w, w / 3, seed + 9, 3)
    return np.clip(b * (1 + fade * n)[..., None], 0, 1)


def fishy(d, x, y, s, col, eye="#ffffff", turn=0.0, fins=None):
    """A fish in one flat colour, s = its length."""
    c, q = math.cos(turn), math.sin(turn)
    P = lambda u, v: (x + (u * c - v * q) * s, y + (u * q + v * c) * s)
    body = [P(0.36 * math.cos(a) + 0.10, 0.19 * math.sin(a)) for a in np.linspace(0, 6.283, 40)]
    d.polygon([P(-0.18, 0), P(-0.50, -0.22), P(-0.42, 0), P(-0.50, 0.22)], fill=fins or col)
    d.polygon([P(0.20, -0.15), P(0.02, -0.30), P(-0.10, -0.13)], fill=fins or col)
    d.polygon(body, fill=col)
    r = 0.035 * s
    ex, ey = P(0.31, -0.045)
    d.ellipse([ex - r, ey - r, ex + r, ey + r], fill=eye)


def persian():
    W, H = 1280, 832
    im = Image.new("RGB", (W, H), "#7a1f2a")
    d = ImageDraw.Draw(im)
    for m, c in ((0, "#1f2f52"), (26, "#d8b26a"), (36, "#1f2f52"), (120, "#d8b26a"), (130, "#8e2632")):
        d.rectangle([m, m, W - m, H - m], fill=c)
    # the border: small fish follow each other round
    def border(n, along, y, flip):
        for i in range(n):
            t = (i + 0.5) / n
            col = ("#d8b26a", "#c8584a", "#8fb0a8")[i % 3]
            if along == "x":
                fishy(d, 130 + t * (W - 260), y, 62, col, "#1f2f52", math.pi if flip else 0)
            else:
                fishy(d, y, 130 + t * (H - 260), 62, col, "#1f2f52", -math.pi / 2 if flip else math.pi / 2)
    border(12, "x", 78, False); border(12, "x", H - 78, True); border(7, "y", W - 78, False); border(7, "y", 78, True)
    for cx, cy in ((78, 78), (W - 78, 78), (78, H - 78), (W - 78, H - 78)):
        for r, c in ((30, "#d8b26a"), (20, "#8e2632"), (9, "#f2e2b8")):
            d.regular_polygon((cx, cy, r), 8, fill=c)
    # the field: a medallion with two carp, corners, little flowers
    rng = np.random.default_rng(4)
    for i in range(90):
        x, y = rng.uniform(165, W - 165), rng.uniform(165, H - 165)
        c = ("#d8b26a", "#c8584a", "#5a7a8a", "#e8d2a0")[i % 4]
        for k in range(6):
            a = k * math.pi / 3
            d.ellipse([x + 8 * math.cos(a) - 4, y + 8 * math.sin(a) - 4, x + 8 * math.cos(a) + 4, y + 8 * math.sin(a) + 4], fill=c)
        d.ellipse([x - 3, y - 3, x + 3, y + 3], fill="#1f2f52")
    def star(cx, cy, rx, ry, col, n=16, dent=0.12):
        d.polygon([(cx + rx * (1 - dent * (i % 2)) * math.cos(math.pi * i / n), cy + ry * (1 - dent * (i % 2)) * math.sin(math.pi * i / n)) for i in range(2 * n)], fill=col)
    for sx in (0, 1):
        for sy in (0, 1):
            cx, cy = (130 if sx == 0 else W - 130), (130 if sy == 0 else H - 130)
            tmp = Image.new("L", (W, H), 0)
            t = ImageDraw.Draw(tmp)
            t.polygon([(cx + 190 * (1 - 0.12 * (i % 2)) * math.cos(math.pi * i / 16), cy + 150 * (1 - 0.12 * (i % 2)) * math.sin(math.pi * i / 16)) for i in range(32)], fill=255)
            box = Image.new("L", (W, H), 0)
            ImageDraw.Draw(box).rectangle([131, 131, W - 131, H - 131], fill=255)
            im.paste(Image.new("RGB", (W, H), "#1f2f52"), (0, 0), Image.fromarray(np.minimum(np.asarray(tmp), np.asarray(box))))
    cx, cy = W / 2, H / 2
    star(cx, cy, 400, 240, "#d8b26a"); star(cx, cy, 384, 226, "#1f2f52"); star(cx, cy, 290, 168, "#d8b26a"); star(cx, cy, 278, 158, "#a83440")
    fishy(d, cx - 20, cy - 56, 270, "#f2e2b8", "#1f2f52", 0.10, "#e0a85a")
    fishy(d, cx + 20, cy + 62, 270, "#e0a85a", "#1f2f52", math.pi + 0.10, "#f2e2b8")
    for s in (-1, 1):
        fishy(d, cx + s * 335, cy, 96, "#c8584a", "#f2e2b8", -math.pi / 2 * s)
    return img(weave(arr(im), 3))


def koi():
    """Round: two koi chase each other in dark water."""
    S = 896
    y, x = np.mgrid[0:S, 0:S]
    r = np.hypot(x - S / 2, y - S / 2) / (S / 2)
    a = np.zeros((S, S, 3)) + hexc("#1c5a6a")
    a = mix(a, "#2a7a86", step(0.0, 0.05, np.sin(r * 34 + 0.6 * np.sin(np.arctan2(y - S / 2, x - S / 2) * 5))) * 0.5)
    im = img(a)
    d = ImageDraw.Draw(im)
    for k in range(2):
        s = 1 if k == 0 else -1
        mid = lambda t: (S / 2 + s * 205 * math.cos(t), S / 2 + s * 205 * math.sin(t))
        body, fin = ("#f7efe0", "#f4c8a0") if k == 0 else ("#e8622c", "#f4a870")
        T = np.linspace(-1.25, 1.05, 60)
        W_ = [82 * math.sin(math.pi * min(1, 0.05 + 0.95 * (i / 59)) ** 0.8) ** 0.8 + 6 for i in range(60)]
        def off(t, w):
            px, py = mid(t)
            return px + s * w * math.cos(t), py + s * w * math.sin(t)
        d.polygon([off(-1.20, 0), off(-1.62, 92), off(-1.46, 8), off(-1.66, -72)], fill=fin)
        for w0 in (1, -1):
            d.polygon([off(0.42, w0 * 66), off(0.12, w0 * 158), off(0.02, w0 * 70)], fill=fin)
        d.polygon([off(t, w) for t, w in zip(T, W_)] + [off(t, -w) for t, w in zip(T[::-1], W_[::-1])], fill=body)
        rng = np.random.default_rng(3 + k)
        for t, w, q in ((-0.55, 10, 44), (0.05, -20, 52), (0.55, 16, 34), (-0.95, -6, 22)):
            pts = [(off(t, w)[0] + q * (1 + 0.25 * math.sin(3 * u + k)) * math.cos(u), off(t, w)[1] + q * (1 + 0.25 * math.cos(2 * u)) * math.sin(u)) for u in np.linspace(0, 6.283, 28)]
            d.polygon(pts, fill="#e8622c" if k == 0 else "#f7efe0")
        for w0 in (1, -1):
            ex, ey = off(0.80, w0 * 34)
            d.ellipse([ex - 13, ey - 13, ex + 13, ey + 13], fill="#ffffff"); d.ellipse([ex - 7, ey - 7, ex + 7, ey + 7], fill="#14202a")
    a = arr(im)
    a = mix(a, "#f0e2c0", step(0.90, 0.905, r) * (1 - step(0.925, 0.93, r)))
    a = mix(a, "#123c48", step(0.925, 0.93, r))
    return img(weave(a, 5))


def wave():
    W, H = 1152, 768
    y, x = np.mgrid[0:H, 0:W]
    a = np.zeros((H, W, 3)) + hexc("#f4e2bc")
    cols = ["#f2b25a", "#ec8a4a", "#e0604a", "#3aa0a8", "#2a7a94", "#1f4f74"]
    for i, c in enumerate(cols):
        edge = H * (0.20 + 0.135 * i) + 34 * np.sin(x / W * 2 * math.pi * 2.0 + i * 0.9) + 12 * np.sin(x / W * 2 * math.pi * 5 + i)
        a = mix(a, c, step(edge - 2, edge + 2, y))
        a = mix(a, "#fff4dc", step(edge - 9, edge - 7, y) * (1 - step(edge - 3, edge - 1, y)))
    r = np.hypot(x - W * 0.76, y - H * 0.15)
    a = mix(a, "#e0604a", 1 - step(70, 73, r))
    return img(weave(a, 7))


def stripe():
    W, H = 1024, 640
    im = Image.new("RGB", (W, H), "#efe6d2")
    d = ImageDraw.Draw(im)
    y = 0
    for w, c in ((36, "#2c4a6a"), (18, "#efe6d2"), (60, "#c8584a"), (12, "#efe6d2"), (12, "#c8584a"), (92, None), (12, "#2c4a6a"), (18, "#efe6d2"), (120, "#7aa8a4")):
        for q in (y, H - y - w):
            if c:
                d.rectangle([0, q, W, q + w], fill=c)
            else:
                for i in range(8):
                    fishy(d, 64 + i * 128, q + w / 2, 100, "#2c4a6a" if i % 2 else "#d89a3a", "#efe6d2", 0 if q == y else math.pi)
        y += w
    return img(weave(arr(im), 8))


def mat():
    """The doormat."""
    W, H = 832, 512
    a = np.zeros((H, W, 3)) + hexc("#b98a50")
    im = img(a)
    d = ImageDraw.Draw(im)
    d.rectangle([22, 22, W - 22, H - 22], outline="#2f2620", width=14)
    text(im, (W / 2, 128), "WIPE YOUR", 118, "#2f2620", fit=640)
    text(im, (W / 2, 250), "FINS", 178, "#2f2620", fit=640)
    d = ImageDraw.Draw(im)
    for i in range(3):
        fishy(d, W / 2 + (i - 1) * 210, 402, 150, "#2f2620" if i != 1 else "#a83a2a", "#b98a50")
    rng = np.random.default_rng(2)
    b = weave(arr(im), 11, 4)
    b *= (1 + rng.normal(0, 0.10, (H, W)))[..., None]
    return img(b)


ALL = dict(rugpersian=(persian, 640, 416), rugkoi=(koi, 448, 448), rugwave=(wave, 576, 384), rugstripe=(stripe, 512, 320), rugmat=(mat, 416, 256))

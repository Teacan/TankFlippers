"""The painter: turns a rendered or drawn study into brush strokes on canvas, and small helpers for skies, seas, paper and print. Pictures are
float arrays (h, w, 3) in 0..1; `cut` files come from sitters.py."""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage as nd

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CUT = os.path.join(ROOT, "Tools", "out", "art", "cut")
FONTS = os.path.join(ROOT, "Assets", "TankFlippers", "Resources", "Fonts")


def hexc(c):
    return np.array([int(c.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)]) if isinstance(c, str) else np.asarray(c, float)


def rgb(c):
    return tuple(int(round(x * 255)) for x in np.clip(hexc(c), 0, 1))


def arr(im):
    return np.asarray(im.convert("RGB"), float) / 255


def img(a):
    return Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))


def blur(a, s):
    return nd.gaussian_filter(a, (s, s, 0) if a.ndim == 3 else s, mode="nearest")


def noise(h, w, cell, seed, octaves=4, stretch=(1, 1)):
    """Soft cloud noise, about -1..1; stretch = (down, across)."""
    rng = np.random.default_rng(seed)
    out, amp, tot = np.zeros((h, w)), 1.0, 0
    for o in range(octaves):
        c = max(cell / 2 ** o, 1.5)
        gh, gw = int(h / c / stretch[0]) + 4, int(w / c / stretch[1]) + 4
        g = rng.normal(size=(gh, gw))
        y, x = np.mgrid[0:h, 0:w]
        out += amp * nd.map_coordinates(g, [y / c / stretch[0] + 1, x / c / stretch[1] + 1], order=3, mode="nearest")
        tot += amp * amp
        amp *= 0.55
    return out / math.sqrt(tot) / 1.4


def ramp(h, w, stops, across=False):
    """A gradient: stops = [(0..1, colour)…] from the top (or from the left)."""
    t = np.linspace(0, 1, w if across else h)
    c = np.stack([np.interp(t, [s[0] for s in stops], [hexc(s[1])[i] for s in stops]) for i in range(3)], -1)
    return np.tile(c[None, :, :], (h, 1, 1)) if across else np.tile(c[:, None, :], (1, w, 1))


def mix(a, b, k):
    k = np.clip(k, 0, 1)
    return a + (hexc(b) - a) * (k[..., None] if np.ndim(k) == 2 else k)


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def grid(h, w):
    y, x = np.mgrid[0:h, 0:w]
    return x / w, y / h


# ---------------------------------------------------------------- what sits for the picture
_cuts = {}


def cut(name, trim=False, flip=False, turn=0):
    k = (name, trim, flip, turn)
    if k not in _cuts:
        im = Image.open(os.path.join(CUT, name + ".png")).convert("RGBA")
        if flip:
            im = im.transpose(Image.FLIP_LEFT_RIGHT)
        if turn:
            im = im.rotate(turn, Image.BICUBIC, expand=True)
        if trim or turn:
            im = im.crop(im.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox())
        _cuts[k] = im
    return _cuts[k].copy()


def tone(im, sat=1.0, gain=1.0, gamma=1.0, tint=None, k=0.0):
    """Changes the colours of a cut-out (or of an array)."""
    a = np.asarray(im, float) / 255 if isinstance(im, Image.Image) else im
    c = np.clip(a[..., :3], 0, 1) ** gamma * gain
    g = c @ np.array([0.3, 0.59, 0.11])
    c = g[..., None] + (c - g[..., None]) * sat
    if tint is not None:
        c = c * (1 - k) + (g[..., None] * hexc(tint) * 1.5) * k
    if not isinstance(im, Image.Image):
        return np.clip(c, 0, 1)
    return Image.fromarray((np.clip(np.dstack([c, a[..., 3]]), 0, 1) * 255).astype(np.uint8), "RGBA")


def lay(a, im, x, y, w=None, h=None, shadow=0.0, off=(0.02, 0.02), soft=0.02, alpha=1.0):
    """Puts a cut-out onto the array a; x, y = its centre and w or h its size, all in parts of the picture."""
    H, W = a.shape[:2]
    s = (w * W / im.width) if w else (h * H / im.height)
    im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
    big = Image.new("RGBA", (W, H))
    big.paste(im, (round(x * W - im.width / 2), round(y * H - im.height / 2)))
    b = np.asarray(big, float) / 255
    if shadow:
        m = nd.shift(b[..., 3], (off[1] * H, off[0] * W), order=1)
        a = a * (1 - shadow * blur(m, soft * W))[..., None]
    k = b[..., 3:] * alpha
    return a * (1 - k) + b[..., :3] * k


# ---------------------------------------------------------------- brush strokes
def flow(a, s):
    """Along which way the shapes run: the angle of the brush at every point."""
    g = blur(a @ np.array([0.3, 0.59, 0.11]), s * 0.5)
    gx, gy = nd.sobel(g, 1), nd.sobel(g, 0)
    xx, yy, xy = blur(gx * gx, s), blur(gy * gy, s), blur(gx * gy, s)
    return 0.5 * np.arctan2(2 * xy, xx - yy) + math.pi / 2, np.sqrt(xx + yy)


def oil(a, seed=1, sizes=(26, 13, 6, 3), length=9, way=None, wayk=0.0, jitter=0.05, relief=0.5, weave=0.03, fine=0.10, keep=None, ground="#6a5238"):
    """The study a as an oil painting. sizes = half widths of the brushes, coarse to fine; way = a field of angles to follow where nothing else is going on
    (wayk 0..1 = how strictly); keep = where the finest brush works everywhere (0..1)."""
    H, W = a.shape[:2]
    rng = np.random.default_rng(seed)
    out = img(np.tile(hexc(ground), (H, W, 1)))
    hgt = Image.new("L", (W, H), 90)
    for li, r in enumerate(sizes):
        ref = blur(a, r * 0.55)
        ang, st = flow(a, max(2.0, r * 0.8))
        if way is not None:
            m = np.clip(wayk + (1 - wayk) * step(0.10, 0.03, st), 0, 1)
            ang = 0.5 * np.arctan2(np.sin(2 * ang) * (1 - m) + np.sin(2 * way) * m, np.cos(2 * ang) * (1 - m) + np.cos(2 * way) * m)
        g = max(2.0, r * (0.95 if li else 0.8))
        ys, xs = np.mgrid[0:H + g:g, 0:W + g:g]
        P = np.stack([xs.ravel(), ys.ravel()], -1) + rng.uniform(-0.5, 0.5, (xs.size, 2)) * g
        ix, iy = np.clip(P[:, 0], 0, W - 1).astype(int), np.clip(P[:, 1], 0, H - 1).astype(int)
        if li:  # a finer brush only where the coarser one was too rough
            err = blur(np.abs(arr(out) - ref).sum(-1), r * 0.5)
            need = err[iy, ix] > fine * (1.6 if li < 2 else 1.0)
            if keep is not None:
                need |= keep[iy, ix] > 0.5
            P, ix, iy = P[need], ix[need], iy[need]
        if not len(P):
            continue
        order = rng.permutation(len(P))
        P, ix, iy = P[order], ix[order], iy[order]
        col = ref[iy, ix]
        col = np.clip(col * (1 + rng.normal(0, jitter, (len(P), 1))) + rng.normal(0, jitter * 0.45, (len(P), 3)), 0, 1)
        n = max(3, int(length * (1 if li < 2 else 0.8)))
        path = np.zeros((n, len(P), 2))
        for side in (1, -1):  # both ways from the middle
            Q, d0 = P.copy(), None
            for k in range(n // 2 + 1):
                i = n // 2 + side * k
                if 0 <= i < n:
                    path[i] = Q
                qx, qy = np.clip(Q[:, 0], 0, W - 1).astype(int), np.clip(Q[:, 1], 0, H - 1).astype(int)
                t = ang[qy, qx]
                d = np.stack([np.cos(t), np.sin(t)], -1)
                if d0 is None:
                    d = d * side
                else:
                    d = np.where((d * d0).sum(-1, keepdims=True) < 0, -d, d)
                    d = d * 0.6 + d0 * 0.4
                d /= np.linalg.norm(d, axis=-1, keepdims=True) + 1e-9
                far = np.abs(ref[qy, qx] - ref[iy, ix]).sum(-1, keepdims=True) > 0.30  # a stroke ends at an edge
                Q = Q + d * r * 0.75 * (~far)
                d0 = d
        dr, dh = ImageDraw.Draw(out), ImageDraw.Draw(hgt)
        L = path.transpose(1, 0, 2)
        d = L[:, -1] - L[:, 0]
        nrm = np.stack([-d[:, 1], d[:, 0]], -1) / (np.linalg.norm(d, axis=1, keepdims=True) + 1e-6)
        C = (col * 255).astype(int)
        hh = rng.integers(70, 190, len(P))
        hairs = 5 if r > 5 else 3 if r > 2.5 else 1
        shade = rng.normal(0, 0.055, (len(P), hairs))
        lift = rng.integers(-60, 60, (len(P), hairs))
        w = max(1, int(round(r * 2)))
        hw = max(1, int(round(2.2 * r / hairs)))
        for i in range(len(P)):
            pts = [tuple(p) for p in L[i]]
            c = tuple(C[i])
            dr.line(pts, c, w, "curve")
            if r > 3:
                for e in (L[i, 0], L[i, -1]):
                    dr.ellipse([e[0] - r * 0.9, e[1] - r * 0.9, e[0] + r * 0.9, e[1] + r * 0.9], c)
            dh.line(pts, int(hh[i]), w)
            if hairs > 1:
                for j in range(hairs):
                    o = nrm[i] * r * (2 * (j + 0.5) / hairs - 1) * 0.92
                    q = [(p[0] + o[0], p[1] + o[1]) for p in L[i]]
                    f = 1 + shade[i, j]
                    dr.line(q, tuple(int(min(255, x * f)) for x in c), hw)
                    dh.line(q, int(hh[i] + lift[i, j]), hw)
    o = arr(out)
    z = blur(np.asarray(hgt, float) / 255, 0.7)
    lit = nd.sobel(z, 0) * 0.55 + nd.sobel(z, 1) * 0.35  # light from the upper left
    o = o * (1 - np.clip(lit, -0.6, 0.6) * relief)[..., None] + np.clip(-lit - 0.25, 0, 1)[..., None] * relief * 0.25
    if weave:
        y, x = np.mgrid[0:H, 0:W]
        o *= (1 + weave * (np.sin(x * 2.2) * np.cos(y * 0.35) * 0.5 + np.sin(y * 2.2) * 0.5))[..., None]
    return np.clip(o, 0, 1)


def varnish(a, age=0.5, seed=3, cracks=0.0):
    """Old: yellow varnish, darker corners, craquelure."""
    H, W = a.shape[:2]
    x, y = grid(H, W)
    d = np.hypot((x - 0.5) * 1.1, (y - 0.5) * 1.1)
    a = a * (1 - 0.55 * age * step(0.38, 0.80, d))[..., None]
    a = a * (1 - age * 0.25 + age * 0.25 * hexc("#f0dcae"))
    if cracks:
        n = np.abs(noise(H, W, 46, seed, 3)) + 0.02 * np.abs(noise(H, W, 9, seed + 1, 1))
        a = a * (1 - cracks * step(0.022, 0.006, n) * step(-0.2, 0.5, noise(H, W, 260, seed + 2, 1)))[..., None]
    return a


# ---------------------------------------------------------------- print
BLENDER_FONTS = os.path.join(os.path.dirname(os.environ.get("BLENDER_EXE", "E:/SteamLibrary/steamapps/common/Blender/blender.exe")), "5.3", "datafiles", "fonts")
_fonts = {}


def font(size, name="changa"):
    """changa = the game's own lettering; i400…i900 = Inter in that weight, kanji = Noto (both free fonts that come with Blender)."""
    k = (int(size), name)
    if k not in _fonts:
        if name[0] == "i":
            f = ImageFont.truetype(os.path.join(BLENDER_FONTS, "Inter.woff2"), int(size))
            f.set_variation_by_axes([a["default"] if b"eight" not in a["name"] else int(name[1:]) for a in f.get_variation_axes()])
        else:
            f = ImageFont.truetype(os.path.join(BLENDER_FONTS, "Noto Sans CJK Regular.woff2") if name == "kanji" else os.path.join(FONTS, "ChangaOne-Regular.ttf"), int(size))
        _fonts[k] = f
    return _fonts[k]


def text(im, xy, s, size, col="#ffffff", anchor="mm", track=0, name="changa", edge=None, ew=0, shadow=None, wide=1.0, bend=0.0, turn=0.0, fit=None):
    """Lettering on an image, sizes in pixels: track = extra space between letters, wide = stretch, bend = arch (parts of the width), turn = degrees, fit = widest it may get."""
    f = font(size, name)
    ws = [f.getlength(c) + track for c in s]
    w = sum(ws) - track
    if fit and w * wide > fit:
        return text(im, xy, s, size * fit / (w * wide), col, anchor, track * fit / (w * wide), name, edge, ew, shadow, wide, bend, turn)
    asc, desc = f.getmetrics()
    pad = int(ew * 2 + size * 0.6 + abs(bend) * w)
    t = Image.new("RGBA", (int(w) + 2 * pad, asc + desc + 2 * pad))
    d = ImageDraw.Draw(t)
    x = pad
    for c, cw in zip(s, ws):
        dy = 0
        u = ((x - pad + cw / 2) / max(w, 1) - 0.5) * 2
        if bend:
            g = Image.new("RGBA", (int(cw + size), int(asc + desc + size)))
            ImageDraw.Draw(g).text((size / 2, size / 2), c, font=f, fill=rgb(col), stroke_width=int(ew), stroke_fill=rgb(edge) if edge else None)
            g = g.rotate(-u * math.degrees(math.atan(bend * 4)) * 0.55, Image.BICUBIC)
            t.alpha_composite(g, (max(0, int(x - size / 2)), max(0, int(pad - size / 2 + bend * w * u * u))))
        else:
            d.text((x, pad + dy), c, font=f, fill=rgb(col), stroke_width=int(ew), stroke_fill=rgb(edge) if edge else None)
        x += cw
    if wide != 1:
        t = t.resize((int(t.width * wide), t.height), Image.LANCZOS)
    cx = t.width / 2
    cy = pad + asc * 0.5 + desc * 0.32
    ox = {"l": pad * wide, "m": cx, "r": t.width - pad * wide}[anchor[0]]
    if turn:
        t2 = t.rotate(turn, Image.BICUBIC, expand=True, center=None)
        ox, cy = t2.width / 2, t2.height / 2
        t = t2
    base = im.convert("RGBA")
    if shadow:
        sh = Image.new("RGBA", t.size, rgb(shadow[0]) + (0,))
        sh.putalpha(t.getchannel("A"))
        _over(base, sh, int(xy[0] - ox + shadow[1]), int(xy[1] - cy + shadow[2]))
    _over(base, t, int(xy[0] - ox), int(xy[1] - cy))
    im.paste(base.convert(im.mode))
    return w * wide


def _over(base, t, x, y):
    big = Image.new("RGBA", base.size)
    big.paste(t, (x, y))
    base.alpha_composite(big)


def paper(a, seed=1, grain=0.03, fold=False, worn=0.0):
    """Printed on paper: grain, a little faded, creases."""
    H, W = a.shape[:2]
    rng = np.random.default_rng(seed)
    a = a * 0.95 + 0.035
    a = a * (1 + grain * nd.gaussian_filter(rng.normal(size=(H, W)), 0.8) * 1.6 + grain * 0.6 * noise(H, W, 60, seed, 3))[..., None]
    x, y = grid(H, W)
    if fold:
        for t, v in ((0.5, x), (1 / 3, y), (2 / 3, y)):
            a = a * (1 + 0.10 * np.exp(-((v - t) / 0.004) ** 2) - 0.07 * np.exp(-((v - t - 0.006) / 0.006) ** 2))[..., None]
    if worn:
        e = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) + 0.012 * noise(H, W, 40, seed + 5, 3)
        a = mix(a, "#e8dcc0", step(0.03 * worn, 0.0, e) * 0.8)
        a = a * (1 - 0.18 * worn * step(0.14, 0.0, e))[..., None]
    return np.clip(a, 0, 1)


def flat(im, levels=5, sat=1.25, soft=1.5):
    """A cut-out as a screen print: few tones, clean edges."""
    a = np.asarray(im, float) / 255
    c = nd.median_filter(blur(a[..., :3], soft), (3, 3, 1))
    v = c.max(-1, keepdims=True)
    q = (np.floor(v * levels) + 0.5) / levels
    c = c / np.maximum(v, 1e-3) * q
    g = c @ np.array([0.3, 0.59, 0.11])
    c = g[..., None] + (c - g[..., None]) * sat
    return Image.fromarray((np.clip(np.dstack([c, a[..., 3]]), 0, 1) * 255).astype(np.uint8), "RGBA")


def outline(im, w, col):
    """A cut-out with a rim round it, like a sticker."""
    p = int(w * 2 + 2)
    big = Image.new("RGBA", (im.width + 2 * p, im.height + 2 * p))
    big.paste(im, (p, p))
    m = nd.distance_transform_edt(np.asarray(big.getchannel("A")) < 128)
    k = np.clip(w + 0.5 - m, 0, 1)
    r = Image.fromarray(np.dstack([np.tile(np.array(rgb(col), np.uint8), (big.height, big.width, 1)), (k * 255).astype(np.uint8)]), "RGBA")
    r.alpha_composite(big)
    return r


def sil(im, col):
    r = Image.new("RGBA", im.size, rgb(col) + (0,))
    r.putalpha(im.getchannel("A"))
    return r


def sketch(im, col="#3a2a1c", hatch=True, seed=1):
    """A cut-out as a pen drawing: edges and hatching on nothing."""
    a = np.asarray(im, float) / 255
    al = a[..., 3]
    g = blur(a[..., :3] @ np.array([0.3, 0.59, 0.11]) * al + (1 - al) * 1.4, 1.2)
    e = np.hypot(nd.sobel(g, 0), nd.sobel(g, 1))
    k = step(0.10, 0.45, e)
    H, W = g.shape
    y, x = np.mgrid[0:H, 0:W]
    n = noise(H, W, 30, seed, 2)
    if hatch:
        for lim, f, t in ((0.52, 9, 0.75), (0.36, 9, -0.75), (0.24, 7, 0.1)):
            u = x * math.cos(t) + y * math.sin(t) + n * 3
            k = np.maximum(k, step(0.30, 0.10, np.abs((u / f) % 1 - 0.5)) * step(lim, lim - 0.1, g) * al * 0.75)
    return Image.fromarray(np.dstack([np.tile(np.array(rgb(col), np.uint8), (H, W, 1)), (np.clip(k, 0, 1) * 255).astype(np.uint8)]), "RGBA")


def shrink(a, w, h):
    im = a if isinstance(a, Image.Image) else img(a)
    return im.convert("RGB").resize((w, h), Image.LANCZOS)

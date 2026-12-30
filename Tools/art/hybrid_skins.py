"""The coats of the four animals nobody can buy (Data/TerraBreeding.cs): the skin of one parent, repainted with ideas of the other.
Run from anywhere: python Tools/art/hybrid_skins.py   (needs numpy and Pillow; writes Resources/Terra/<model>_<skin>.png)"""
import os
import uuid

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
TERRA = os.path.join(HERE, "..", "..", "Assets", "TankFlippers", "Resources", "Terra")


def load(name):
    return np.asarray(Image.open(os.path.join(TERRA, name + ".png")).convert("RGB")).astype(float) / 255


def hsv(a):
    mx, mn = a.max(-1), a.min(-1)
    d = mx - mn
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    dd = np.where(d == 0, 1, d)
    h = np.where(mx == r, ((g - b) / dd) % 6, np.where(mx == g, (b - r) / dd + 2, (r - g) / dd + 4)) * 60
    return np.where(d == 0, 0, h), np.where(mx == 0, 0, d / np.where(mx == 0, 1, mx)), mx


def col(h):
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255


def tint(a, mask, c, keep=0.8):
    """Everything under the mask in a new colour; light and shade stay."""
    lum = a @ np.array([0.3, 0.59, 0.11])
    mid = np.median(lum[mask]) if mask.any() else 0.5
    k = np.clip((lum / max(mid, 0.05)) ** keep, 0.45, 1.35)[..., None]
    out = a.copy()
    out[mask] = np.clip(c * k, 0, 1)[mask]
    return out


def dots(size, gap, seed):
    """Points all over the picture, none too close to another."""
    rng = np.random.default_rng(seed)
    pts = []
    for _ in range(size * size // (gap * gap) * 14):
        p = rng.uniform(0, size, 2)
        if all((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2 > gap * gap for q in pts):
            pts.append(p)
    return pts, rng


def blob(a, mask, at, r, c, rng, wobble=0.18, hole=0.0, gapped=False):
    """A round spot with an uneven edge, or a ring with a gap or two (rosette)."""
    n = a.shape[0]
    x0, x1, y0, y1 = [int(np.clip(v, 0, n)) for v in (at[0] - r * 1.5, at[0] + r * 1.5 + 1, at[1] - r * 1.5, at[1] + r * 1.5 + 1)]
    yy, xx = np.mgrid[y0:y1, x0:x1]
    ang = np.arctan2(yy - at[1], xx - at[0])
    ph = rng.uniform(0, 6.28, 3)
    edge = r * (1 + wobble * np.sin(ang * 2 + ph[0]) + wobble * 0.6 * np.sin(ang * 3 + ph[1]))
    d = np.hypot(xx - at[0], yy - at[1])
    k = np.clip(edge - d + 0.5, 0, 1)
    if hole > 0:
        k *= np.clip(d - edge * hole + 0.5, 0, 1)
    if gapped:
        k *= np.sin(ang * 1.5 + ph[2]) ** 2 > 0.12
    k = (k * mask[y0:y1, x0:x1])[..., None]
    a[y0:y1, x0:x1] = a[y0:y1, x0:x1] * (1 - k) + c * k


def save(a, name, like):
    path = os.path.join(TERRA, name + ".png")
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path, optimize=True)
    if not os.path.exists(path + ".meta"):
        with open(os.path.join(TERRA, like + ".png.meta"), newline="") as f:
            lines = f.read().split("\n")
        lines = ["guid: " + uuid.uuid4().hex if s.startswith("guid:") else s for s in lines]
        with open(path + ".meta", "w", newline="") as f:
            f.write("\n".join(lines))
    print(name)


def leopard_dragon():
    a = load("BeardedDragon")
    h, s, v = hsv(a)
    coat = (v > 0.36) & (s > 0.3)
    a = tint(a, coat, col("ffcf3e"), 0.7)
    pts, rng = dots(512, 25, 4)
    for p in pts:
        r = rng.uniform(6.5, 9.5)
        blob(a, coat, p, r * 0.62, col("e88a24"), rng)
        blob(a, coat, p, r, col("2a1a16"), rng, 0.2, 0.56, True)
    pts, rng = dots(512, 15, 9)
    for p in pts:
        blob(a, coat & (a[..., 2] > 0.12) & (a[..., 0] > 0.8), p, rng.uniform(1.4, 2.4), col("3a2418"), rng)
    save(a, "BeardedDragon_leopard", "BeardedDragon_citrus")


def popcorn_snake():
    a = load("CornSnake")
    h, s, v = hsv(a)
    black = (v < 0.35)
    red = (s > 0.6) & ((h < 13) | (h > 345)) & (v > 0.35)
    orange = (s > 0.45) & (h >= 13) & (h < 45) & (v > 0.5)
    belly = np.zeros_like(black)
    belly[:, :28] = True
    belly[:, 480:] = True
    out = tint(a, orange, col("ffe08a"), 0.6)
    out[red] = col("e8a020")
    out[black & belly] = col("d8202c")
    out[black & ~belly & (np.arange(512)[None, :] < 100)] = col("b06a14")
    # popped corn: three or four white puffs on every saddle, crumbs in between
    ys, xs = np.nonzero(red[:, :100])
    rng = np.random.default_rng(2)
    free = orange | red | (black & ~belly)
    for _ in range(150):
        i = rng.integers(len(ys))
        p = (xs[i] + rng.uniform(-2, 2), ys[i] + rng.uniform(-2, 2))
        blob(out, free, p, rng.uniform(3.2, 5.4), col("f0d9a0"), rng, 0.25)
        blob(out, free, (p[0] - 0.7, p[1] - 0.7), rng.uniform(2.4, 4.2), col("fffdf2"), rng, 0.25)
    save(out, "CornSnake_popcorn", "CornSnake_snow")


def bubblegum_frog():
    a = load("RedEyedTreeFrog")
    h, s, v = hsv(a)
    green = (h > 75) & (h < 170) & (s > 0.35)
    orange = (h > 15) & (h < 45) & (s > 0.55) & (v > 0.5)
    blue = (h > 200) & (h < 260) & (s > 0.4)
    a = tint(a, green, col("ff78bc"), 0.6)
    a = tint(a, orange, col("52e0cc"), 0.6)
    a = tint(a, blue, col("8f6cff"), 0.6)
    pts, rng = dots(512, 24, 21)
    for p in pts:
        r = rng.uniform(3.5, 8.0)
        blob(a, green, p, r, col("ff4fa4") if rng.random() < 0.6 else col("ffb4dc"), rng, 0.06)
        blob(a, green, (p[0] - r * 0.3, p[1] - r * 0.35), r * 0.28, col("fff2fa"), rng, 0.0)
    save(a, "RedEyedTreeFrog_bubblegum", "RedEyedTreeFrog_moonlight")


def undecided_chameleon():
    a = load("VeiledChameleon")
    h, s, v = hsv(a)
    skin = (v > 0.3) & (s > 0.32) & (h > 25) & (h < 150)
    band = skin & ((h < 62) | (v < 0.5))
    pal = [col(c) for c in ("ff8a2a", "9a5cff", "22b8b0", "ff5a9a", "ffd02e", "3f8cff", "7ad23a")]
    pts, rng = dots(512, 46, 12)
    yy, xx = np.mgrid[0:512, 0:512]
    wob = 5 * np.sin(yy * 0.16) + 4 * np.sin(xx * 0.21 + yy * 0.07)
    d = np.stack([np.hypot(xx + wob - p[0], yy + wob * 0.7 - p[1]) for p in pts])
    order = np.argsort(d, 0)
    pick = rng.integers(0, len(pal), len(pts))
    near, second = order[0], order[1]
    lum = a @ np.array([0.3, 0.59, 0.11])
    k = np.clip((lum / np.median(lum[skin])) ** 0.7, 0.55, 1.25)[..., None]
    paint = np.stack(pal)[pick[near]]
    # (the old stripes are still there: in the next colour of the neighbour, it really can't make up its mind)
    stripes = np.stack(pal)[(pick[second] + 2) % len(pal)]
    paint = np.where(band[..., None], stripes, paint)
    rim = (np.take_along_axis(d, second[None], 0)[0] - np.take_along_axis(d, near[None], 0)[0]) < 2.2
    paint = np.where((rim & ~band)[..., None], np.minimum(paint * 0.6 + 0.4, 1), paint)
    out = a.copy()
    out[skin] = np.clip(paint * np.clip(k, 0.75, 1.15), 0, 1)[skin]
    save(out, "VeiledChameleon_undecided", "VeiledChameleon_turquoise")


leopard_dragon()
popcorn_snake()
bubblegum_frog()
undecided_chameleon()

"""Aquascape materials: repeating pictures of stone, wood and soil (colour + height in the alpha channel) -> Resources/Scape/N_*.png.
The game makes the normal maps from the heights (Art/Props/NatArt.cs). Order = the layer in the shader (TF_Natural.hlsl): see SOLIDS."""
from p_tiles import *
from tflib import _h
SOUT = os.path.join(ROOT, "Assets", "TankFlippers", "Resources", "Scape"); os.makedirs(SOUT, exist_ok=True)
def lp(a, b, t): return a + (b - a) * t
SOLIDS = ["river", "shard", "boulder", "slate", "cork", "soil", "sand", "drift", "bark", "moss", "gravel"]
def png4(path, img, a):
    A = (np.clip(np.dstack([img, a])[::-1], 0, 1) * 255 + 0.5).astype(np.uint8); h, w = A.shape[:2]
    # (each row as the difference to the one above: noisy pictures pack a lot tighter)
    F = A.astype(np.int16).copy(); F[1:] -= A[:-1]; F = (F & 255).astype(np.uint8); raw = b"".join((b"\2" if y else b"\0") + F[y].tobytes() for y in range(h)); ck = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + ck(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + ck(b"IDAT", zlib.compress(raw, 9)) + ck(b"IEND", b""))
def warp(X, Y, n, a, s=0): return X + (pf(X, Y, n, n, s, 3) - 0.5) * a, Y + (pf(X, Y, n, n, s + 71, 3) - 0.5) * a
def ridge(X, Y, nx, ny, s=0, o=3): return sum(0.5 ** k * (1 - np.abs(2 * pn(X, Y, nx * 2 ** k, ny * 2 ** k, s + k * 9) - 1)) for k in range(o)) / sum(0.5 ** k for k in range(o))
def cr(X, Y, n, s, w): d, e, i, *_ = pc_(X, Y, n, n, s, 0.9); return sstep(w, 0.0, e - d), i
def blur(a, k):
    for r in k: a = (a + np.roll(a, r, 0) + np.roll(a, -r, 0) + np.roll(a, r, 1) + np.roll(a, -r, 1)) / 5
    return a

def solid(name, S=512):
    y, x = np.mgrid[0:S, 0:S]; X, Y = (x + 0.5) / S, (y + 0.5) / S; f = globals()["t_" + name]; C, H = f(X, Y); H = np.clip(H, 0, 1)
    cav = np.clip((blur(H, (1, 2, 4, 8)) - H) * 1.6, -0.12, 0.5); C = C * (1 - cav)[..., None]; png4(os.path.join(SOUT, "N_" + name + ".png"), C, H); return C, H

def t_river(X, Y):   # dark river pebble: smooth, matt, fine speckle, a few pale veins
    a, b = warp(X, Y, 3, 0.12); n = pf(a, b, 4, 4, 1, 5); sp = pn(X, Y, 170, 170, 5); C = lp(hexc("#454b52"), hexc("#6d757c"), n[..., None] * 1.0); C = mx(C, "#8d969c", sstep(0.72, 0.95, sp) * 0.45); C = mx(C, "#22262b", sstep(0.74, 0.95, pn(X, Y, 140, 140, 9)) * 0.5)
    v = sstep(0.93, 0.985, ridge(a, b, 2, 3, 40, 2)) * sstep(0.45, 0.7, pf(X, Y, 3, 3, 8)); C = mx(C, "#a9b1b4", v * 0.55); return C, 0.55 + 0.18 * (n - 0.5) + 0.12 * (pf(X, Y, 60, 60, 3, 2) - 0.5) + v * 0.04
def t_shard(X, Y):   # petrified shards: long thin flakes along x, violet grey with ochre in the folds
    a, b = warp(X, Y, 4, 0.06, 3); l = ridge(a, b, 4, 22, 11, 3); g = pf(a, b, 9, 80, 21, 3); big = pf(a, b, 3, 9, 31, 3); fold = sstep(0.8, 0.97, ridge(a, b, 3, 13, 51, 2)); chip = pf(X, Y, 26, 48, 71, 2); H = 0.12 + 0.36 * l + 0.24 * g + 0.2 * big + 0.12 * chip - fold * 0.22
    C = lp(hexc("#51484b"), hexc("#a8a09d"), sstep(0.22, 0.72, H)[..., None]); C = mx(C, "#8f7660", sstep(0.52, 0.75, pf(X, Y, 5, 11, 61)) * 0.4); C = mx(C, "#cbc5c0", sstep(0.56, 0.8, H) * 0.5); C = mx(C, "#2a2427", sstep(0.34, 0.14, H) * 0.75); return C, H
def t_boulder(X, Y): # grey-green boulder: soft mottling, a few hairline cracks that end somewhere, small pits
    a, b = warp(X, Y, 3, 0.16, 5); n = pf(a, b, 3, 3, 2, 5); a2, b2 = warp(X, Y, 5, 0.11, 9); c1, _ = cr(a2, b2, 3, 8, 0.022); c1 = c1 * sstep(0.46, 0.6, pf(X, Y, 3, 3, 81)); c2, _ = cr(*warp(X, Y, 7, 0.08, 19), 8, 18, 0.02); c2 = c2 * sstep(0.52, 0.66, pf(X, Y, 4, 4, 33)); pit = sstep(0.8, 0.95, pn(X, Y, 90, 90, 7)); f = pf(X, Y, 46, 46, 4, 3); H = 0.58 + 0.42 * (n - 0.5) + 0.2 * (f - 0.5) - 0.34 * c1 - 0.16 * c2 - 0.12 * pit
    C = lp(hexc("#55605c"), hexc("#9aa49c"), sstep(0.2, 0.8, n)[..., None]); C = mx(C, "#7d8a72", sstep(0.5, 0.75, pf(X, Y, 5, 5, 44)) * 0.45); C = mx(C, "#c2c8c0", sstep(0.55, 0.8, f) * 0.3); C = mx(C, "#2b302d", np.clip(c1 * 0.8 + c2 * 0.45, 0, 1)); C = mx(C, "#c4cac2", sstep(0.7, 0.95, pn(X, Y, 120, 120, 3)) * 0.3); return C, H
def t_slate(X, Y):   # slate: many thin layers along x, broken off here and there, rust stains
    a, b = warp(X, Y, 5, 0.05, 7); ed = np.array([0, .035, .08, .105, .17, .2, .265, .29, .33, .41, .44, .475, .55, .575, .63, .70, .725, .78, .83, .855, .92, .95, 1.0]); L = len(ed) - 1; q = np.mod(b, 1); i = np.clip(np.searchsorted(ed, q, "right") - 1, 0, L - 1); w = ed[i + 1] - ed[i]; fr = (q - ed[i]) / w; z = np.zeros_like(i); r = lambda k: _h(i, z, z, k)
    br = pn(a + r(9), i / L + 0.5 / L, 6, L, 41); st = pf(a, b, 6, 90, 5, 3); ch = pf(X, Y, 18, 40, 13, 3); lev = np.clip(0.3 + 0.5 * r(3) + 0.4 * (br - 0.5), 0, 1); edge = np.minimum(fr, 1 - fr) * w; e = sstep(0.0, 0.006, edge); H = 0.12 + 0.5 * lev * (0.55 + 0.45 * e) + 0.2 * st + 0.18 * ch - 0.05
    C = lp(hexc("#41494f"), hexc("#89949a"), (0.35 * r(5) + 0.35 * st + 0.3 * ch)[..., None]); C = mx(C, "#8a7a62", sstep(0.56, 0.76, pf(X, Y, 4, 9, 23)) * 0.42); C = mx(C, "#b5bfc1", sstep(0.62, 0.85, H) * 0.4); C = mx(C, "#1b1f22", np.clip((1 - e) * 0.55 + sstep(0.34, 0.16, H) * 0.6, 0, 0.85)); return C, H
def fur(X, Y, nx, ny, s, w, wx=0.12):   # long furrows along x that run dry and start again
    a, b = warp(X, Y, 4, wx, s); a, b = warp(a, b, 9, 0.03, s + 3); n = pn(a, b, nx, ny, s) - 0.5; g = lambda ax: (np.roll(n, -1, ax) - np.roll(n, 1, ax)) / 2; v = np.abs(n) / np.maximum(np.hypot(g(0), g(1)), 0.25 * ny / X.shape[0]) * 512 / X.shape[0]; q = w * 40 * sstep(0.3, 0.7, pf(X, Y, 6, 9, s + 5)) + 0.01; return sstep(1.0, 0.1, v / q) * sstep(0.15, 0.5, q / (w * 40))
def t_cork(X, Y):    # cork oak: rough crusts in layers along x, brown shade between them (no lines: real cork has no ink)
    a, b = warp(X, Y, 4, 0.1, 3); a, b = warp(a, b, 11, 0.03, 9); l = ridge(a, b, 2, 13, 11, 3); g = pf(a, b, 7, 76, 5, 3); m = pf(a, b, 4, 11, 45, 4); c = pf(X, Y, 58, 82, 25, 2); gap = sstep(0.62, 0.36, l) * sstep(0.34, 0.6, pf(X, Y, 4, 8, 65)); pit = sstep(0.72, 0.92, pn(a, b, 34, 58, 7))
    H = 0.08 + 0.34 * l + 0.2 * g + 0.22 * m + 0.24 * c - 0.26 * gap - 0.12 * pit; C = lp(hexc("#6b4f38"), hexc("#bc9d78"), sstep(0.26, 0.72, H)[..., None]); C = mx(C, "#8c8070", sstep(0.45, 0.68, pf(X, Y, 5, 8, 75)) * 0.5); C = mx(C, "#2b1c12", np.clip(gap * 0.72 + pit * 0.4 + sstep(0.3, 0.12, H) * 0.4, 0, 0.88)); C = mx(C, "#dcc6a2", sstep(0.62, 0.82, H) * 0.42); return C, H
def grains(X, Y, n, s, rough=0.85, k=2):
    H = np.zeros(X.shape); I = H.copy()
    for j in range(k):
        m = [n, int(n * 1.7), int(n * 2.6)][j]; d, e, i, ox, oy = pc_(X, Y, m, m, s + j * 9, rough); h = np.sqrt(np.clip(1 - (d / 0.62) ** 2, 0, 1)) * (0.55 + 0.45 * i) * [1, 0.72, 0.5][j]; t = h > H; H = np.where(t, h, H); I = np.where(t, _h((i * 9999).astype(int), 0 * ox.astype(int), 0 * ox.astype(int), s + 5), I)
    return H, I
def t_soil(X, Y):    # aqua soil: round clay granules, dark brown
    H, I = grains(X, Y, 34, 5); C = pal(I, "#3a281c", "#4a3322", "#2c1e16", "#5a4030", "#40291a"); C = mx(C, "#120c08", sstep(0.5, 0.15, H) * 0.85); return C, 0.1 + 0.85 * H
def t_sand(X, Y):    # fine pale quartz sand
    H, I = grains(X, Y, 84, 15); C = pal(I, "#e3d2ae", "#d6c096", "#efe3c8", "#cbb183", "#f4ecd8", "#bfa67c", "#dcc9a2"); C = mx(C, "#8a7450", sstep(0.5, 0.1, H) * 0.55); C *= (0.93 + 0.14 * pf(X, Y, 4, 4, 3))[..., None]; return C, 0.3 + 0.5 * H + 0.2 * (pf(X, Y, 5, 5, 4) - 0.5)
def t_drift(X, Y):   # driftwood: the grain runs along x, washed smooth, open cracks
    a, b = warp(X, Y, 3, 0.06, 3); g = pf(a, b, 4, 64, 5, 3); g2 = pf(a, b, 2, 17, 15, 4); f = pf(a, b, 10, 128, 35, 2); crk = sstep(0.88, 0.97, ridge(a, b, 3, 15, 25, 2)) * sstep(0.48, 0.62, pf(X, Y, 5, 5, 45)); H = 0.16 + 0.34 * g + 0.28 * g2 + 0.18 * f - 0.42 * crk
    C = lp(hexc("#54371f"), hexc("#ab825a"), sstep(0.25, 0.75, 0.5 * g + 0.35 * g2 + 0.15 * f)[..., None]); C = mx(C, "#8c6040", sstep(0.4, 0.7, pf(X, Y, 3, 6, 55)) * 0.4); C = mx(C, "#c9a57c", sstep(0.6, 0.8, H) * 0.3); C = mx(C, "#1e120a", crk * 0.9); return C, H
def t_bark(X, Y):    # root bark: rough ropes along x that part and meet again, shade in the folds
    a, b = warp(X, Y, 3, 0.12, 13); a, b = warp(a, b, 8, 0.045, 19); l = ridge(a, b, 2, 12, 33, 3); l2 = ridge(a, b, 5, 30, 43, 2); g = pf(a, b, 8, 84, 7, 3); m = pf(a, b, 4, 14, 47, 4); c = pf(X, Y, 44, 76, 27, 2); fold = np.maximum(sstep(0.6, 0.34, l) * sstep(0.32, 0.58, pf(X, Y, 4, 7, 85)), sstep(0.36, 0.16, l2) * 0.6)
    H = 0.08 + 0.34 * l + 0.14 * l2 + 0.18 * g + 0.2 * m + 0.2 * c - 0.26 * fold; C = lp(hexc("#432b1d"), hexc("#8f6a4c"), sstep(0.24, 0.72, H)[..., None]); C = mx(C, "#74604d", sstep(0.45, 0.68, pf(X, Y, 5, 8, 65)) * 0.5); C = mx(C, "#1c110a", np.clip(fold * 0.74 + sstep(0.28, 0.1, H) * 0.4, 0, 0.88)); C = mx(C, "#b8977a", sstep(0.62, 0.82, H) * 0.45); return C, H
def t_moss(X, Y):    # a moss mat from above: little stars, dark between them
    H = np.zeros(X.shape); I = H.copy()
    for j in range(3):
        n = [22, 31, 43][j]; d, e, i, ox, oy = pc_(X, Y, n, n, 60 + j * 7, 0.9); t = np.arctan2(oy, ox); rr = np.hypot(ox, oy); ar = 0.5 + 0.5 * np.cos(t * 6 + i * 40); h = np.clip(1 - rr / 0.62, 0, 1) * (0.45 + 0.55 * ar) * (0.7 + 0.3 * i) * (1 - 0.12 * j); k = h > H; H = np.where(k, h, H); I = np.where(k, i, I)
    H = np.clip(H * 1.25, 0, 1); C = lp(hexc("#2c4212"), hexc("#86a834"), sstep(0.1, 0.8, H)[..., None]); C = mx(C, "#c2cf58", sstep(0.7, 0.98, H) * 0.7); C = mx(C, "#5a7426", (I > 0.7) * 0.4); C = mx(C, "#101a06", sstep(0.25, 0.05, H) * 0.8); return C, 0.08 + 0.9 * H
def t_gravel(X, Y):  # river gravel: golden and brown pebbles of all sizes
    H, I = grains(X, Y, 13, 25, 0.9, 3); C = pal(I, "#b08a50", "#8a6a44", "#c8a468", "#6e5a44", "#d8bc84", "#94785a", "#7a6c5c", "#a8783c"); C *= (0.88 + 0.24 * pn(X, Y, 90, 90, 3))[..., None]; C = mx(C, "#1c140c", sstep(0.42, 0.08, H) * 0.88); return C, 0.05 + 0.92 * H

def solids(names=None, sheet="s_solids.png"):
    r = []; k = names or SOLIDS
    for n in k: C, H = solid(n); r.append(np.vstack([np.tile(C[::2, ::2], (2, 1, 1)), np.repeat(H[::2, ::2, None], 3, -1)]))
    png(os.path.join(SHOTS, sheet), np.hstack(r)); return dict(n=k)

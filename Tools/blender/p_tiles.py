"""Terrarium walls and floors as repeating relief tiles (height + colour), and three posters rendered from the models.
Walls: x = along the wall, y = up, z = out of it. Floors: x, y on the ground, z = up. All tiles repeat in both directions."""
from p_gear import *
from tflib import _h

# ------------------------------------------------ repeating noise (whole cells per tile)
def pn(X, Y, nx, ny, s=0):
    x, y = X * nx, Y * ny; i, j = np.floor(x).astype(int), np.floor(y).astype(int); u, v = x - i, y - j; u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v); h = lambda a, b: _h(np.mod(a, nx), np.mod(b, ny), 0 * a, s + 31)
    return (h(i, j) * (1 - u) + h(i + 1, j) * u) * (1 - v) + (h(i, j + 1) * (1 - u) + h(i + 1, j + 1) * u) * v
def pf(X, Y, nx, ny, s=0, o=3): return sum(0.5 ** k * pn(X, Y, nx * 2 ** k, ny * 2 ** k, s + k * 9) for k in range(o)) / sum(0.5 ** k for k in range(o))
def pc_(X, Y, nx, ny, s=0, jit=0.8):
    """repeating Worley cells -> nearest, second nearest, random value, offset to the cell's middle"""
    x, y = X * nx, Y * ny; i, j = np.floor(x).astype(int), np.floor(y).astype(int); d1 = np.full(x.shape, 9.0); d2 = d1.copy(); idv = 0 * x; ox = 0 * x; oy = 0 * x
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            p, q = np.mod(i + a, nx), np.mod(j + b, ny); z = 0 * p; cx = i + a + 0.5 + (_h(p, q, z, s) - 0.5) * jit; cy = j + b + 0.5 + (_h(p, q, z, s + 1) - 0.5) * jit; d = np.hypot(x - cx, y - cy); n = d < d1
            d2 = np.where(n, d1, np.minimum(d2, d)); idv = np.where(n, _h(p, q, z, s + 2), idv); ox = np.where(n, x - cx, ox); oy = np.where(n, y - cy, oy); d1 = np.where(n, d, d1)
    return d1, d2, idv, ox, oy
def shards(X, Y, nx, s, L, W, kind="leaf", tilt=0.5, layers=2, ang=None):
    """Loose flat things lying over each other -> height 0..1, random value, along -1..1, across -1..1, hit"""
    H = np.zeros(X.shape); I = 0 * H; A = 0 * H; B = 0 * H; hit = np.zeros(X.shape, bool)
    for l in range(layers):
        x, y = X * nx + 0.37 * l * 0, Y * nx; i, j = np.floor(x).astype(int), np.floor(y).astype(int); S = s + l * 50
        for a in range(-2, 3):
            for b in range(-2, 3):
                p, q = np.mod(i + a, nx), np.mod(j + b, nx); z = 0 * p; r = lambda k: _h(p, q, z, S + k); cx = i + a + r(0); cy = j + b + r(1); t = r(2) * 6.283 if ang is None else ang[0] + (r(2) - 0.5) * ang[1]; dx, dy = x - cx, y - cy; k = 0.75 + 0.5 * r(4)
                u = (dx * np.cos(t) + dy * np.sin(t)) / (L * k); v = (-dx * np.sin(t) + dy * np.cos(t)) / (W * k)
                if kind == "leaf": m = np.abs(v) < np.clip(1 - np.abs(u) ** 1.7, 0, 1) * (1 - 0.35 * u); m &= np.abs(u) < 1
                elif kind == "chip": m = (np.abs(u) + 0.25 * np.abs(v) < 1) & (np.abs(v) < 0.92 - 0.2 * r(5) * u)
                else: m = np.hypot(u, v) < 0.86 + 0.1 * np.cos(np.arctan2(v, u) * 3 + r(5) * 9) + 0.05 * np.cos(np.arctan2(v, u) * 5 + r(6) * 9)
                h = 0.12 + 0.55 * r(3) + 0.12 * l + tilt * 0.2 * u * (r(6) - 0.5) * 2 + 0.1 * (1 - v * v); n = m & (h > H); H = np.where(n, h, H); I = np.where(n, r(7), I); A = np.where(n, u, A); B = np.where(n, v, B); hit |= m
    return H, I, A, B, hit
def pal(I, *cs):
    c = np.array([hexc(x) for x in cs]); f = np.clip(I, 0, 0.9999) * len(cs); return c[f.astype(int)]
def C_(c, X): return np.broadcast_to(hexc(c), X.shape + (3,)).copy()
def mx(C, c, t): return C + ((hexc(c) if isinstance(c, str) else c) - C) * np.clip(t, 0, 1)[..., None]
def trace(b, S, X, Y, top):
    """the body seen from the front, repeated over the tile's edges -> height, part number"""
    P0 = np.stack([X * S, Y * S, np.full(X.shape, top)], -1); ps = []
    for p in b.parts:
        for dx in (-S, 0, S):
            for dy in (-S, 0, S):
                m = p["k"] + 0.01
                if p["hi"][0] + dx + m > 0 and p["lo"][0] + dx - m < S and p["hi"][1] + dy + m > 0 and p["lo"][1] + dy - m < S: ps.append((p, V(dx, dy, 0)))
    z = np.full(X.shape, top)
    def D(P):
        d = np.full(P.shape[:-1], 9.0); e = d.copy(); t = np.zeros(P.shape[:-1], int)
        for p, o in ps:
            if p["cut"]: d = smax(d, -p["fn"](P - o), p["k"]); continue
            q = p["fn"](P - o); t = np.where(q < e, b.parts.index(p) if False else p.setdefault("no", len([0 for x in b.parts if "no" in x])), t); e = np.minimum(e, q); d = smin(d, q, p["k"])
        return d, t
    for _ in range(34): P0[..., 2] = z; d, t = D(P0); z = np.maximum(z - d * 0.85, 0)
    return z, t
def tile(name, S, depth, h, C, ao=1.0, floor=False):
    """h in metres [row = y, column = x], colours 0..1 (sRGB). Writes <name>.png (the colours) and <name>.bytes (TFT1: heights and colours at half size)."""
    b = h.copy(); n, w = h.shape
    for k in (1, 2, 4, 8): k = max(1, k * n // 256); b = (b + np.roll(b, k, 0) + np.roll(b, -k, 0) + np.roll(b, k, 1) + np.roll(b, -k, 1)) / 5
    C = np.clip(C * (1 - np.clip((b - h) / depth * 3.2 * ao, -0.12, 0.62))[..., None], 0, 1); half = lambda a: (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4; h2 = half(h); write_tile(name, S, depth, h2, half(C)); png(os.path.join(OUT, name + ".png"), C)
    n, w = h2.shape; y, x = np.mgrid[0:n + 1, 0:w + 1]; g = lambda a: a[y % n, x % w]; P = np.stack([x / w * S, y / n * S, g(h2)], -1).reshape(-1, 3); T = grid_tris(n + 1, w + 1)[:, ::-1].copy(); return make_obj(name, P, T, normals(P, T), g(half(C)).reshape(-1, 3), kind="tile", srgb=True), len(P), len(T)
def write_tile(name, S, depth, h, C): open(os.path.join(OUT, name + ".bytes"), "wb").write(b"TFT1" + struct.pack("<HHff", h.shape[1], h.shape[0], S, depth) + (np.clip(h / depth, 0, 1) * 65535).astype("<u2").tobytes() + (C * 255 + 0.5).astype("u1").tobytes())
def grid_(n=256, m=None): m = m or n; y, x = np.mgrid[0:n, 0:m]; return (x + 0.5) / m, (y + 0.5) / n
def up(h, S): return (np.roll(h, 1, 0) - np.roll(h, -1, 0)) / (2 * S / h.shape[0])   # > 0 = looks up

W_, DW = 0.5, 0.1
# ------------------------------------------------ walls
def w_cork():
    X, Y = grid_(); x = X + 0.03 * (pn(X, Y, 3, 6, 4) - 0.5); d, e, i, ox, oy = pc_(x, Y, 9, 4, 3, 0.9); g = e - d; g2 = pf(x, Y, 34, 6, 8, 2); h = sstep(0.0, 0.34, g) * (0.42 + 0.4 * i) + 0.16 * (g2 - 0.5) * sstep(0.05, 0.3, g) + 0.1 * pn(X, Y, 3, 3, 2); C = C_("#8a6244", X); C = mx(C, "#b98a60", i * 0.9); C = mx(C, "#e0bc90", sstep(0.62, 0.85, g2) * 0.55); C = mx(C, "#4a3022", sstep(0.2, 0.02, g)); C = mx(C, "#7d9a4a", sstep(0.6, 0.75, pf(X, Y, 6, 5, 21)) * sstep(0.3, 0.05, g) * 0.8); return tile("TWCork", W_, DW, h * 0.075, C)
def w_xaxim():
    X, Y = grid_(); x = X + 0.05 * (pf(X, Y, 3, 4, 4) - 0.5); f = pn(x, Y, 36, 5, 1) * 0.6 + pn(x, Y, 64, 9, 2) * 0.4; lump = pf(X, Y, 4, 4, 6); h = 0.12 + 0.55 * lump + 0.38 * (f - 0.5); C = mx(C_("#33241a", X), "#7a5a3c", sstep(0.35, 0.8, f)); C = mx(C, "#a88050", sstep(0.72, 0.9, f) * 0.5); m = sstep(0.55, 0.7, pf(X, Y, 5, 5, 15)); k = pc_(X, Y, 26, 26, 4); h = h + m * (0.1 + 0.12 * np.clip(1 - k[0], 0, 1)); C = mx(C, mx(C_("#3f7a2a", X), "#8cc84a", np.clip(1.1 - k[0] * 1.4, 0, 1)), m); return tile("TWTreeFern", W_, DW, np.clip(h, 0.02, 1) * 0.085, C)
def w_burrow():
    X, Y = grid_(); b = Body(); S = W_; b.box((S / 2, S / 2, -0.02), (S, S, 0.05), 0.0, 0.0, "wall"); r = rnd(6)
    for c, q in (((0.1, 0.11), 0.09), ((0.36, 0.2), 0.12), ((0.2, 0.36), 0.11), ((0.45, 0.42), 0.09)): b.ell((c[0], c[1], 0.01), (q, q * 0.8, 0.055), 0.05)
    for a, z in (((0.02, 0.055), 0.2), ((0.27, 0.27), 0.22), ((0.33, 0.045), 0.15)): b.chain([(a[0], a[1], 0.045), (a[0] + z * 0.5, a[1] + 0.012, 0.055), (a[0] + z, a[1] - 0.004, 0.045)], [0.013, 0.018, 0.013], 0.022, "ledge")
    HO = [((0.12, 0.125), 0.036), ((0.36, 0.13), 0.028), ((0.37, 0.345), 0.04), ((0.17, 0.4), 0.03), ((0.235, 0.2), 0.022), ((0.47, 0.235), 0.024)]
    for c, q in HO: b.chain([(c[0], c[1], 0.02), (c[0], c[1], 0.075)], [q * 1.32, q * 1.05], 0.02, "lip"); b.chain([(c[0] + 0.004, c[1] - 0.003, 0.0), (c[0], c[1], 0.12)], [q * 0.85, q], 0.012, "hole", cut=True)
    z, t = trace(b, S, X, Y, 0.1); hole = 0 * X
    for c, q in HO:
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1): hole = np.maximum(hole, sstep(q * 1.02, q * 0.7, np.hypot(X * S - c[0] - dx * S, Y * S - c[1] - dy * S)))
    h = z + 0.004 * (pf(X, Y, 14, 14, 3) - 0.5); C = mx(C_("#b8683e", X), "#dc9462", pf(X, Y, 5, 7, 4)); C = mx(C, "#f0b888", sstep(0.3, 1.2, up(h, S)) * 0.6); C = mx(C, "#8a4628", sstep(0.55, 0.8, pf(X, Y, 20, 24, 9)) * 0.4); C = mx(C, "#2a1510", hole * 0.94); return tile("TWBurrow", W_, DW, h, C, 0.8)
def w_ledges():
    X, Y = grid_(); yb = np.array([0, 0.09, 0.2, 0.27, 0.39, 0.5, 0.6, 0.73, 0.82, 1.0]); y = np.mod(Y + 0.02 * (pn(X, Y, 3, 3, 5) - 0.5), 1); j = np.clip(np.searchsorted(yb, y, side="right") - 1, 0, 8); f = (y - yb[j]) / (yb[j + 1] - yb[j]); r = np.array([0.35, 0.8, 0.5, 0.95, 0.42, 0.7, 0.34, 0.88, 0.55])[j]; lobe = sum((j == k) * pf(X, 0 * X, 5, 1, 40 + k * 3) for k in range(9)); d = r * (0.62 + 0.7 * (lobe - 0.4)); h = d * np.clip(1 - (np.abs(f - 0.55) * 2) ** 7 * 0.4, 0, 1) * np.where(f > 0.94, 0.92, 1) + 0.05 * (pf(X, Y, 16, 34, 7) - 0.5); C = pal(np.array([0.05, 0.3, 0.75, 0.5, 0.9, 0.2, 0.65, 0.4, 0.8])[j], "#c8643a", "#e08a54", "#f0b47c", "#d87846", "#f6cc9a"); C = mx(C, "#a84c2a", sstep(0.35, 0.75, np.sin(Y * 6.283 * 30 + 3 * pn(X, Y, 5, 5, 2))) * 0.35); C = mx(C, "#ffe0b4", sstep(0.4, 1.6, up(h * 0.09, W_)) * 0.6); C = mx(C, "#7a3420", sstep(0.08, 0.0, f) * 0.7); return tile("TWLedges", W_, DW, np.clip(h, 0.03, 1) * 0.092, C, 0.9)
def w_fig():
    X, Y = grid_(); H, I, A, B, hit = shards(X, Y, 17, 5, 0.78, 0.62, "leaf", 1.2, 3); lump = pf(X, Y, 4, 4, 2); h = 0.2 + 0.4 * lump + 0.34 * H; C = pal(I, "#3f9a3a", "#5cb848", "#2f8436", "#7acc54", "#4aa840"); C = mx(C, "#d4f0a0", sstep(0.12, 0.0, np.abs(B)) * 0.55 * hit); C = mx(C, "#a4e070", np.clip(np.abs(B) - 0.4, 0, 1) * 0.6); C = np.where(hit[..., None], C, hexc("#1c3a1e")); C = mx(C, "#1c4a22", sstep(0.45, 0.2, H) * 0.65); return tile("TWFig", W_, DW, h * 0.08, C, 1.1)
def w_jungle():
    X, Y = grid_(); S = W_; d, e, i, ox, oy = pc_(X, Y, 4, 5, 12, 0.8); dome = np.clip(1 - d ** 2 * 1.5, 0, 1) ** 0.5; rk = 0.12 + 0.5 * dome * (0.6 + 0.4 * i) + 0.14 * (pf(X, Y, 8, 8, 3) - 0.5); b = Body(); r = rnd(4)
    for x0, dx, w in ((0.06, 0.05, 0.011), (0.2, -0.06, 0.015), (0.31, 0.04, 0.009), (0.43, -0.03, 0.013)):
        pts = [(x0 + dx * math.sin(q * 6.283) + 0.012 * math.sin(q * 12.566 + x0 * 30), q * S, 0.052 + 0.012 * math.sin(q * 6.283 + x0 * 20)) for q in np.linspace(0, 1, 13)]; b.chain(pts, w, 0.012, "root")
    b.curve([(0.2, 0.12, 0.05), (0.27, 0.2, 0.056), (0.33, 0.24, 0.05), (0.4, 0.33, 0.052)], [0.009, 0.007, 0.005, 0.0005], 5, k=0.012, tag="root"); z, t = trace(b, S, X, Y, 0.1); h0 = np.clip(rk, 0.02, 1) * 0.08; h = np.maximum(h0, z); root = z > h0; h = h + 0.003 * (pf(X, Y, 40, 12, 6) - 0.5) * root; ms = sstep(0.2, 0.9, up(h, S) + 1.1 * (pf(X, Y, 6, 6, 9) - 0.45)) * (1 - 0.6 * root); k = pc_(X, Y, 30, 30, 4)
    C = mx(C_("#5e625a", X), "#8e9284", pf(X, Y, 7, 7, 5)); C = mx(C, "#3a3e38", sstep(0.22, 0.02, e - d)); R = mx(C_("#8a603c", X), "#b88a5a", pn(X, Y, 60, 10, 3)); C = np.where(root[..., None], R, C); C = mx(C, mx(C_("#3f7f28", X), "#96d24e", np.clip(1.15 - k[0] * 1.4, 0, 1)), ms); return tile("TWJungle", W_, DW, h + ms * 0.005 * np.clip(1 - k[0], 0, 1), C)
def w_coco():
    X, Y = grid_(); a = pn(X + 0.06 * np.sin(Y * 12.566), Y, 80, 12, 1); b = pn(X, Y + 0.05 * np.sin(X * 12.566), 11, 74, 2); w = pn(X, Y, 9, 9, 5); f = np.where(w > 0.5, a, b); sx = np.abs(np.mod(X * 2, 1) - 0.5) * 2; sy = np.abs(np.mod(Y * 2, 1) - 0.5) * 2; seam = np.maximum(sstep(0.955, 0.985, sx), sstep(0.955, 0.985, sy)); st = seam * (np.sin((X + Y) * 6.283 * 26) > 0.1); puff = (1 - sx ** 6) * (1 - sy ** 6); h = 0.16 + 0.34 * puff + 0.2 * (f - 0.5); C = mx(C_("#6a4526", X), "#c48f56", sstep(0.25, 0.85, f)); C = mx(C, "#3e2614", seam * 0.6); C = mx(C, "#ecd49c", st * 0.9); return tile("TWCoco", W_, DW, np.clip(h + st * 0.12, 0.02, 1) * 0.05, C, 0.9)
def spiral(u, v): r = np.hypot(u, v); a = np.arctan2(v, u); return (np.abs(np.mod(r * 3.2 - a / 6.283, 1) - 0.5) < 0.2) & (r < 0.85)
def geckoface(u, v): e = np.minimum(np.hypot(np.abs(u) - 0.42, v - 0.3), 9); return (np.abs(e - 0.22) < 0.07) | (e < 0.08) | ((np.abs(np.hypot(u, v - 0.35) - 0.78) < 0.06) & (v < -0.05)) | (np.hypot(np.abs(u) - 0.09, v - 0.02) < 0.045)
def lizard2(u, v): b = (np.hypot(u / 0.22, (v - 0.08) / 0.42) < 1) | (np.hypot(u / 0.2, (v - 0.58) / 0.2) < 1); t = (np.abs(u - 0.18 * np.sin(v * 5 + 1.4)) < 0.05 + 0.05 * (v + 0.9)) & (v < -0.2) & (v > -0.92); l = np.zeros(u.shape, bool); [l.__ior__((np.abs(v - y0 - k * (np.abs(u) - 0.15)) < 0.055) & (np.abs(u) < 0.5)) for y0, k in ((0.3, 0.7), (-0.1, -0.7))]; return b | t | l
def w_lost():
    X, Y = grid_(); ny = 5; j = np.floor(Y * ny).astype(int); nx = np.array([3, 4, 2, 4, 3])[j]; of = np.array([0.0, 0.3, 0.1, 0.7, 0.45])[j]; q = X * nx + of; i = np.mod(np.floor(q), nx); u = np.mod(q, 1) * 2 - 1; v = np.mod(Y * ny, 1) * 2 - 1; ax = W_ / nx * 0.5; ay = W_ / ny * 0.5; ex = np.minimum((1 - np.abs(u)) * ax, (1 - np.abs(v)) * ay); rnd_ = _h(i.astype(int), j, 0 * j, 5); h = sstep(0.0008, 0.009, ex) * (0.5 + 0.34 * rnd_); asp = ax / ay; U, V_ = u * asp, v; car = np.zeros(X.shape, bool)
    for (jj, ii, f) in ((2, 0, geckoface), (2, 1, spiral), (0, 1, spiral), (4, 1, lizard2), (1, 2, spiral), (3, 0, lizard2)): m = (j == jj) & (i == ii); g = f(U / 0.86, V_ / 0.86); fr = ex < 0.0135; car |= m & (g & ~fr)
    h = h - 0.17 * car + 0.05 * (pf(X, Y, 14, 14, 3) - 0.5); C = mx(C_("#8c8670", X), "#b8b094", rnd_ * 0.9); C = mx(C, "#6a6654", pf(X, Y, 9, 9, 8) * 0.5); C = mx(C, "#4c4a3c", car * 0.75); C = mx(C, "#3a3c2e", sstep(0.007, 0.001, ex)); k = pc_(X, Y, 30, 30, 4); ms = sstep(0.55, 0.72, pf(X, Y, 5, 5, 19) + 0.16 * sstep(0.014, 0.002, ex)) * ~car; C = mx(C, mx(C_("#3f7f28", X), "#96d24e", np.clip(1.15 - k[0] * 1.4, 0, 1)), ms); return tile("TWLost", W_, DW, np.clip(h + ms * 0.08 * (1 - k[0]), 0.02, 1) * 0.08, C)
def w_termite():
    X, Y = grid_(); x = X + 0.02 * np.sin(Y * 6.283 + 1) + 0.02 * (pf(X, Y, 5, 4, 3) - 0.5); d = np.abs(np.mod(x * 5 + 0.0, 1) - 0.5) * 2; i = np.mod(np.floor(x * 5), 5).astype(int); r = np.array([0.95, 0.6, 0.85, 0.5, 0.75])[i]; h = 0.12 + r * np.sqrt(np.clip(1 - d ** 2, 0, 1)) * (0.62 + 0.3 * pf(X, Y, 5, 3, 7)) + 0.18 * (pf(X, Y, 14, 10, 4) - 0.5); p = pc_(X, Y, 6, 6, 23, 0.7); ho = (p[2] > 0.5) * sstep(0.23, 0.13, np.hypot(p[3], p[4] * 0.75)); rim = (p[2] > 0.5) * sstep(0.36, 0.24, np.hypot(p[3], p[4] * 0.75)); h = h + rim * 0.1 - ho * 0.55; C = mx(C_("#a8583a", X), "#d68e60", pf(X, Y, 8, 8, 5)); C = mx(C, "#7e3c26", sstep(0.72, 1.0, d) * 0.7); C = mx(C, "#ecae7c", sstep(0.6, 0.85, pn(X, Y, 34, 30, 9)) * 0.35); C = mx(C, "#28120c", ho * 0.92); return tile("TWTermite", W_, DW, np.clip(h, 0.01, 1) * 0.088, C, 0.9)
def w_pueblo():
    X, Y = grid_(); S = W_; b = Body(); b.box((S / 2, S / 2, -0.03), (S, S, 0.045), 0.0, 0.0, "wall"); bl = [((0.085, 0.1), (0.078, 0.098), 0.078), ((0.25, 0.07), (0.08, 0.068), 0.092), ((0.415, 0.115), (0.078, 0.112), 0.072), ((0.13, 0.27), (0.1, 0.075), 0.056), ((0.33, 0.25), (0.092, 0.095), 0.062), ((0.46, 0.33), (0.055, 0.1), 0.044), ((0.22, 0.4), (0.085, 0.07), 0.046), ((0.05, 0.4), (0.07, 0.07), 0.04), ((0.37, 0.42), (0.06, 0.07), 0.036)]
    for c, h, z in bl: b.box((c[0], c[1], z / 2 - 0.01), (h[0], h[1], z / 2 + 0.01), 0.009, 0.004, "house"); [b.chain([(c[0] + q * h[0] * 0.6, c[1] + h[1] - 0.016, z - 0.01), (c[0] + q * h[0] * 0.6, c[1] + h[1] - 0.016, z + 0.012)], 0.0052, 0.001, "beam") for q in (-1, 0, 1)]
    WN = [((0.06, 0.05), (0.018, 0.034)), ((0.115, 0.13), (0.013, 0.014)), ((0.04, 0.15), (0.012, 0.013)), ((0.25, 0.045), (0.019, 0.034)), ((0.3, 0.095), (0.012, 0.013)), ((0.39, 0.06), (0.018, 0.036)), ((0.445, 0.16), (0.014, 0.016)), ((0.1, 0.24), (0.017, 0.032)), ((0.175, 0.29), (0.012, 0.013)), ((0.32, 0.23), (0.018, 0.034)), ((0.375, 0.29), (0.012, 0.014)), ((0.46, 0.35), (0.014, 0.018)), ((0.2, 0.4), (0.014, 0.018)), ((0.26, 0.42), (0.011, 0.012)), ((0.05, 0.41), (0.013, 0.015)), ((0.375, 0.43), (0.013, 0.015))]
    for c, h in WN: b.box((c[0], c[1], 0.06), (h[0], h[1], 0.045), 0.008, 0.002, "win", cut=True)
    for x, y0, y1, z in ((0.345, 0.0, 0.17, 0.099), (0.185, 0.14, 0.215, 0.099), (0.255, 0.33, 0.44, 0.069)): [b.chain([(x + s * 0.0125, y0, z), (x + s * 0.0105, y1, z - 0.01)], 0.0034, 0.0, "ladder") for s in (1, -1)]; [b.chain([(x - 0.012, y, z - 0.004), (x + 0.012, y, z - 0.004)], 0.0027, 0.0, "ladder") for y in np.arange(y0 + 0.014, y1, 0.019)]
    z, t = trace(b, S, X, Y, 0.115); no = {p.get("no"): p["tag"] for p in b.parts}; tg = np.vectorize(lambda k: {"beam": 1, "ladder": 2}.get(no.get(k), 0))(t); win = 0 * X; lit = 0 * X
    for q, (c, h) in enumerate(WN):
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1): m = sstep(0.0, 0.0035, np.minimum(h[0] - np.abs(X * S - c[0] - dx * S), h[1] - np.abs(Y * S - c[1] - dy * S))); win = np.maximum(win, m); lit = np.maximum(lit, m * (q % 4 == 1))
    win *= tg == 0; C = mx(C_("#d8a070", X), "#f0c496", pf(X, Y, 6, 6, 4)); C = mx(C, "#c07e52", sstep(0.6, 0.75, pf(X, Y, 12, 5, 9)) * 0.5); C = mx(C, "#ffe4bc", sstep(0.5, 2.0, up(z, S)) * 0.7); C = np.where((tg == 1)[..., None], hexc("#7a4a2c"), C); C = np.where((tg == 2)[..., None], hexc("#a8743c"), C); C = mx(C, "#3a2018", win * 0.92); C = mx(C, "#ffb648", lit); return tile("TWPueblo", W_, 0.115, z + 0.0015 * (pf(X, Y, 20, 20, 6) - 0.5), C, 0.75)
WALLS = [w_cork, w_xaxim, w_burrow, w_ledges, w_fig, w_jungle, w_coco, w_lost, w_termite, w_pueblo]

# ------------------------------------------------ floors
F_, DF = 0.36, 0.016
def f_coco():
    X, Y = grid_(); H, I, A, B, hit = shards(X, Y, 26, 4, 0.62, 0.3, "blob", 1, 2); fb = pn(X + 0.05 * np.sin(Y * 18.85), Y, 14, 70, 3); h = 0.18 + 0.42 * H + 0.2 * pf(X, Y, 6, 6, 1); C = pal(I, "#5a3a24", "#7a5234", "#4a2e1c", "#8e6440", "#66442a"); C = np.where(hit[..., None], C, hexc("#38241a")); C = mx(C, "#b48a58", sstep(0.86, 0.95, fb) * 0.8); return tile("TFCoco", F_, DF, h * 0.012, C, floor=True)
def f_desert():
    X, Y = grid_(); w = 0.5 + 0.5 * np.sin(6.283 * (Y * 9 + 0.7 * np.sin(6.283 * X) + 0.5 * pn(X, Y, 3, 3, 2))); m = sstep(0.35, 0.65, pf(X, Y, 3, 3, 5)); d, e, i, ox, oy = pc_(X, Y, 13, 13, 7, 0.9); st = (i > 0.86) * np.clip(1 - (d / 0.3) ** 2, 0, 1) ** 0.5; h = 0.3 + 0.24 * w * m + 0.1 * pf(X, Y, 8, 8, 3) + 0.4 * st; C = mx(C_("#d89a62", X), "#f2c48c", 0.2 + 0.7 * w * m + 0.2 * pf(X, Y, 40, 40, 2)); C = mx(C, "#c07a48", (1 - m) * 0.35); C = np.where((st > 0)[..., None], pal(np.mod(i * 37, 1), "#b86a44", "#e8d0b0", "#8e5c44"), C); return tile("TFDesert", F_, DF, h * 0.013, C, floor=True)
def f_sphag():
    X, Y = grid_(); d, e, i, ox, oy = pc_(X, Y, 20, 20, 3, 0.9); a = np.arctan2(oy, ox); star = np.clip(1 - d * (1.15 + 0.42 * np.cos(a * 6 + i * 9)), 0, 1); lump = pf(X, Y, 4, 4, 2); h = 0.18 + 0.4 * lump + 0.42 * star; C = pal(i, "#7aa83c", "#9cc84a", "#c4d86a", "#648f34", "#b4c85a"); C = mx(C, "#eef4b0", sstep(0.5, 0.95, star) * 0.75); C = mx(C, "#3c5a22", sstep(0.35, 0.05, star) * 0.8); C = mx(C, "#c87a5a", (i > 0.93) * star * 0.8); return tile("TFSphagnum", F_, DF, h * 0.016, C, floor=True)
def f_forest():
    X, Y = grid_(); H, I, A, B, hit = shards(X, Y, 9, 6, 0.86, 0.42, "leaf", 1.2, 3); h = 0.1 + 0.62 * H + 0.12 * pf(X, Y, 6, 6, 4); C = pal(I, "#a8642e", "#7a4826", "#c88a40", "#8e5a34", "#b8482a", "#6a4a30", "#d8a452"); C = mx(C, "#4a2c18", sstep(0.09, 0.02, np.abs(B)) * 0.7 * hit); C = mx(C, "#f0c070", np.clip(np.abs(B) - 0.45, 0, 1) * 0.5); C = np.where(hit[..., None], C, mx(C_("#38281c", X), "#5a4230", pn(X, Y, 40, 40, 2))); return tile("TFForest", F_, DF, h * 0.014, C, 1.1, floor=True)
def f_cork():
    X, Y = grid_(); H, I, A, B, hit = shards(X, Y, 22, 9, 0.62, 0.52, "blob", 1.4, 3); C = pal(I, "#b8865a", "#d4a878", "#9a6c46", "#e4c08e", "#86593a"); C = mx(C, "#6a4630", (pn(X, Y, 90, 90, 2) > 0.72) * 0.45); C = np.where(hit[..., None], C, hexc("#4e3424")); return tile("TFCork", F_, DF, (0.1 + 0.75 * H) * 0.0145, C, 1.1, floor=True)
def f_mud():
    X, Y = grid_(); x, y = X + 0.02 * (pn(X, Y, 9, 9, 2) - 0.5), Y + 0.02 * (pn(X, Y, 9, 9, 3) - 0.5); d, e, i, ox, oy = pc_(x, y, 6, 6, 8, 0.85); g = e - d; d2, e2, i2, _, _ = pc_(x, y, 15, 15, 18, 0.9); s = (e2 - d2); h = sstep(0.01, 0.1, g) * (0.6 + 0.16 * i + 0.2 * sstep(0.4, 0.08, g)) - 0.1 * sstep(0.07, 0.01, s) * (i > 0.4) + 0.05 * pf(X, Y, 18, 18, 4); C = mx(C_("#b89068", X), "#d8b48a", i); C = mx(C, "#ecd0a8", sstep(0.3, 0.1, g) * 0.6); C = mx(C, "#8a6446", sstep(0.06, 0.0, s) * 0.6 * (i > 0.4)); C = mx(C, "#4a3020", sstep(0.09, 0.02, g)); return tile("TFMud", F_, DF, np.clip(h, 0.02, 1) * 0.0135, C, floor=True)
def f_beech():
    X, Y = grid_(); H, I, A, B, hit = shards(X, Y, 17, 2, 0.72, 0.42, "chip", 1.6, 3); C = pal(I, "#e8c490", "#d4a870", "#f4dcb0", "#c89660", "#ecd0a0"); C = mx(C, "#b88450", (np.mod(B * 3 + I * 5, 1) < 0.24) * 0.4); C = np.where(hit[..., None], C, hexc("#8a6440")); return tile("TFBeech", F_, DF, (0.08 + 0.8 * H) * 0.0145, C, 1.1, floor=True)
def f_carpet():
    X, Y = grid_(); n = pn(X, Y, 62, 62, 1); r = pn(X, Y, 9, 9, 2); rib = 0.5 + 0.5 * np.sin(Y * 6.283 * 24); h = 0.25 + 0.3 * n + 0.12 * rib; C = mx(C_("#1f7a3c", X), "#58c454", n * 0.8 + 0.2 * r); C = mx(C, "#125a2c", sstep(0.4, 0.05, rib) * 0.45); return tile("TFCarpet", F_, DF, h * 0.008, C, 0.7, floor=True)
def f_paper():
    X, Y = grid_(); a, b = np.mod((X + Y) * 7, 1), np.mod((X - Y) * 7, 1); g = np.minimum(np.minimum(a, 1 - a), np.minimum(b, 1 - b)); puff = sstep(0.0, 0.32, g); h = 0.24 + 0.34 * puff + 0.03 * pn(X, Y, 60, 60, 2); C = mx(C_("#dfe6ec", X), "#ffffff", puff); nx = 4; u, v = np.mod(X * nx, 1) * 2 - 1, np.mod(Y * nx + 0.5 * np.mod(np.floor(X * nx), 2), 1) * 2 - 1; t = np.where(np.mod(np.floor(X * nx), 2) == 0, 0.6, -0.7); u, v = u * np.cos(t) - v * np.sin(t), u * np.sin(t) + v * np.cos(t); C = mx(C, "#6ab4e8", lizard2(u / 0.6, v / 0.6) * 0.85); cx = np.abs(np.mod(X, 1) - 0.5) > 0.494; return tile("TFPaper", F_, DF, h * 0.0085, mx(C, "#b8c4d0", cx * 0.7), 0.6, floor=True)
def f_leca():
    X, Y = grid_(); H = 0 * X; I = 0 * X
    for l in range(2): d, e, i, ox, oy = pc_(X, Y, 19, 19, 5 + l * 7, 0.7); z = np.clip(1 - (d / 0.62) ** 2, 0, 1) ** 0.5 * 0.7 + 0.25 * i * (d < 0.62); n = z > H; H = np.where(n, z, H); I = np.where(n, i, I)
    C = pal(np.mod(I * 11, 1), "#b8683c", "#9a5230", "#cc8050", "#a85c38"); C = mx(C, "#e8a878", (pn(X, Y, 90, 90, 3) > 0.7) * 0.35 * (H > 0.2)); C = mx(C, "#3a1e14", sstep(0.3, 0.05, H) * 0.85); m = sstep(0.62, 0.72, pf(X, Y, 4, 4, 13)); k = pc_(X, Y, 34, 34, 4); H = np.maximum(H, m * (0.75 + 0.2 * (1 - k[0]))); C = mx(C, mx(C_("#4a8a2c", X), "#a4d85a", np.clip(1.15 - k[0] * 1.4, 0, 1)), m); return tile("TFLeca", F_, DF, np.clip(H, 0.04, 1) * 0.0155, C, 0.9, floor=True)
FLOORS = [f_coco, f_desert, f_sphag, f_forest, f_cork, f_mud, f_beech, f_carpet, f_paper, f_leca]

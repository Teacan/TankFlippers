"""Aquascape leaves: every moss and leaf is modelled once, laid out on a sheet and photographed (colour + cut-out) -> Resources/Scape/L_moss.png, L_leaf.png.
A cell is (x0, y0, x1, y1) in 1/8 of the sheet, y up. In a cell: x -0.5..0.5 (times its shape), y 0 = the root .. 1 = the tip."""
from s_tex import *

MOSS = ["java", "christmas", "spiky", "weeping", "flame", "peacock", "fissidens", "star", "riccia", "riccardia", "pellia", "minichristmas", "pad", "red", "cushion", "roots"]
CELL = {("moss", n): (i % 4 * 2, i // 4 * 2, i % 4 * 2 + 2, i // 4 * 2 + 2) for i, n in enumerate(MOSS)}
CELL.update({("leaf", k): v for k, v in dict(bolbitis=(0, 0, 2, 4), javafern=(2, 0, 3, 4), vallis=(3, 0, 4, 4), feather=(4, 0, 6, 4), fern=(6, 0, 8, 4), grass=(0, 4, 2, 6), hygro=(2, 4, 3, 6), anubias=(3, 4, 4, 6), buce=(4, 4, 5, 6),
    rotala=(5, 4, 6, 6), lily=(6, 4, 8, 6), carpet=(0, 6, 2, 8), ficus=(2, 6, 4, 8), frogbit=(4, 6, 6, 8), ivy=(6, 6, 8, 8)).items()})

class Sheet:
    def __init__(s): s.P = []; s.N = []; s.C = []; s.T = []; s.n = 0
    def add(s, P, T, N, C): s.P.append(P); s.N.append(N); s.C.append(np.broadcast_to(C, P.shape)); s.T.append(np.asarray(T) + s.n); s.n += len(P)
    def tube(s, pts, r, col, nv=5): m = tube(pts, r, nv); s.add(m[0], m[1], m[2], col if np.ndim(col) == 2 else hexc(col))
    def flakes(s, B, D, L, W, col, r, tilt=0.6, prof=(0.0, 0.85, 1.0, 0.7, 0.0), nz=1.0):
        """Many little flat leaves: B = where they sit, D = where they point (n, 3), L, W = size, col = (n, 3)."""
        B = np.asarray(B, float); n = len(B); D = np.asarray(D, float); D = D / np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-9); L = np.broadcast_to(L, n)[:, None]; W = np.broadcast_to(W, n)[:, None]; Z = np.array([0, 0, nz]) + (r.rand(n, 3) - 0.5) * 2 * tilt; S = np.cross(D, Z); S /= np.maximum(np.linalg.norm(S, axis=1, keepdims=True), 1e-9); Nn = np.cross(S, D); Nn *= np.sign(Nn[:, 2:3] + 1e-9)
        m = len(prof); P = np.zeros((n, m, 3, 3)); Q = np.zeros_like(P); C = np.zeros_like(P); u = np.linspace(0, 1, m)
        for j in range(m):
            for k, e in enumerate((-1, 0, 1)): P[:, j, k] = B + D * L * u[j] + S * W * prof[j] * e * 0.5 + Nn * W * (0.16 * abs(e)); q = Nn - S * e * 0.55; Q[:, j, k] = q / np.linalg.norm(q, axis=1, keepdims=True); C[:, j, k] = col * (0.82 + 0.3 * u[j]) * (1.0 if e else 1.1)
        t = []
        for j in range(m - 1):
            for k in range(2): a = j * 3 + k; t += [(a, a + 3, a + 4), (a, a + 4, a + 1)]
        T = (np.arange(n)[:, None, None] * (m * 3) + np.array(t)[None]).reshape(-1, 3); s.add(P.reshape(-1, 3), T, Q.reshape(-1, 3), np.clip(C, 0, 1).reshape(-1, 3))
    def blade(s, pts, w, prof, cols, vein=None, nu=28, nv=13, fold=0.12, wave=(0, 0), dots=None, rib="#d8e8a0", zz=0.0, seed=0):
        """One big leaf seen from the front, with veins. cols = (edge, middle, tip)."""
        C0 = spline([(p[0], p[1], p[2] if len(p) > 2 else 0) for p in pts], max(2, nu // (len(pts) - 1))); n = len(C0); u = np.linspace(0, 1, n); d = np.gradient(C0, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); x = np.cross(d, V(0, 0, 1)); x /= np.linalg.norm(x, axis=1, keepdims=True); e = np.linspace(-1, 1, nv)
        W = w * np.interp(u, np.linspace(0, 1, len(prof)), prof); P = C0[:, None] + x[:, None] * (W[:, None] * e[None])[..., None]; P = P + np.stack([0 * P[..., 0], 0 * P[..., 0], fold * w * np.abs(e)[None] + wave[0] * np.sin(u[:, None] * wave[1] + e[None] * 1.5) * np.abs(e)[None] + zz], -1); T = grid_tris(n, nv); N = normals(P.reshape(-1, 3), T); N *= np.sign(N[:, 2:3].mean() + 1e-9)
        U, E = np.meshgrid(u, e, indexing="ij"); c = lp(hexc(cols[1]), hexc(cols[0]), (np.abs(E) ** 1.5)[..., None]); c = lp(c, hexc(cols[2]), sstep(0.55, 1.0, U)[..., None]); 
        if vein: f, k, a = vein; v = np.abs(np.mod((U + np.abs(E) * k) * f, 1) - 0.5); c = lp(c, hexc(rib), (sstep(0.14, 0.0, v) * a * (1 - np.abs(E) * 0.6))[..., None]); c = c * (0.9 + 0.2 * sstep(0.1, 0.5, v))[..., None]
        c = lp(c, hexc(rib), (sstep(0.13, 0.02, np.abs(E)) * 0.55)[..., None])
        if dots: c = lp(c, hexc(dots), (noise(np.stack([U * 40, E * 9, 0 * U + seed], -1)) > 0.86)[..., None] * 0.7)
        s.add(P.reshape(-1, 3), T, N, np.clip(c, 0, 1).reshape(-1, 3))

def rn(s): return np.random.RandomState(s)
def cr_(a, b, t): return lp(hexc(a), hexc(b), np.clip(np.asarray(t), 0, 1)[..., None])
def along(C, n): # n even points on a polyline, with directions
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(C, axis=0), axis=1))]; t = np.linspace(0, d[-1], n); P = np.stack([np.interp(t, d, C[:, i]) for i in range(3)], 1); D = np.gradient(P, axis=0); return P, D / np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-9)
def stem(r, x, a, L, bend=0.25, sag=0.0, n=14, y=0.0):
    """a = lean in degrees, bend = how much it curls to the side it leans to, sag = how far the tip falls"""
    t = np.linspace(0, 1, n); an = np.radians(a + t * bend * a + (r.rand() - 0.5) * 16 * t); X = np.cumsum(np.sin(an)) / n * L; Y = np.cumsum(np.cos(an)) / n * L - sag * L * t ** 2.4; return np.stack([x + X - X[0], y + Y - Y[0], (r.rand() - 0.5) * 0.25 * t * L], 1)
def leafy(S, r, C, dens, L, W, col, spread=55, taper=0.7, two=False, prof=(0.0, 0.85, 1.0, 0.7, 0.0)):
    """Little leaves on both sides of a stem."""
    ln = np.linalg.norm(np.diff(C, axis=0), axis=1).sum(); n = max(3, int(ln * dens)); P, D = along(C, n); u = np.linspace(0, 1, n); sd = np.where(np.arange(n) % 2, 1, -1); th = np.radians(spread * (1 - 0.45 * u) * (1 + (0 if two else 0.5) * (r.rand(n) - 0.5))) * sd; c, s = np.cos(th), np.sin(th); E = np.stack([D[:, 0] * c + D[:, 1] * s, -D[:, 0] * s + D[:, 1] * c, D[:, 2] + (0 if two else 1) * (r.rand(n) - 0.35) * 0.8], 1)
    g = (1 - taper * u ** 1.6); S.flakes(P, E, L * g * (0.8 + 0.4 * r.rand(n)), W * g, cr_(col[0], col[1], u * 0.75 + 0.35 * r.rand(n) - 0.05), r, 0.25 if two else 0.7, prof)
def frond(S, r, C, side, L0, dens, col, lf=(0.05, 0.02), sp=55, tri=1.0, st="#4a6a24"):
    """A stem with side branches that are leafy themselves (moss frond). tri = 1: longest at the foot, 0: all alike."""
    S.tube(C, [0.006, 0.003], st, 4); n = side; P, D = along(C, n + 2); P, D = P[1:], D[1:]; leafy(S, r, C, dens, lf[0], lf[1], col, sp)
    for i in range(n):
        u = i / n; sd = 1 if i % 2 else -1; a = np.radians(sp + (r.rand() - 0.5) * 18) * sd; c, s = np.cos(a), np.sin(a); d = V(D[i, 0] * c + D[i, 1] * s, -D[i, 0] * s + D[i, 1] * c, 0.1 * r.rand()); L = L0 * (1 - tri * u) * (0.75 + 0.4 * r.rand()) + 0.03; t = np.linspace(0, 1, 6)[:, None]; B = P[i] + d * L * t + V(0, -0.1 * L, 0) * t * t + D[i] * L * 0.25 * t * t; leafy(S, r, B, dens, lf[0] * 0.85, lf[1], col, sp, 0.6)

G1, G2 = "#2f6a1c", "#86c244"
def m_java(S, r):
    for i in range(11): a = -62 + 124 * i / 10 + r.rand() * 10 - 5; frond(S, r, stem(r, 0.012 * (i - 5), a, 0.78 + 0.2 * r.rand() - abs(a) * 0.0022, 0.1), 6, 0.24, 80, ("#2a6a24", "#79c04a"), (0.058, 0.024), 42, 0.5)
def m_christmas(S, r):
    for i in range(7): a = -66 + 132 * i / 6 + r.rand() * 8; frond(S, r, stem(r, 0.02 * (i - 3), a, 0.86 - abs(a) * 0.002, 0.35, 0.12), 15, 0.27, 120, ("#2c6e1e", "#8fd048"), (0.05, 0.028), 62, 1.0)
def m_spiky(S, r):
    for i in range(9): a = -46 + 92 * i / 8 + r.rand() * 10 - 5; frond(S, r, stem(r, 0.02 * (i - 4), a, 0.92 - abs(a) * 0.003, 0.05), 17, 0.13, 115, ("#357c1f", "#a0d850"), (0.048, 0.02), 46, 0.65)
def m_weeping(S, r):
    for i in range(12): sd = 1 if i % 2 else -1; a = sd * (18 + 8 * (i // 2)); C = stem(r, sd * 0.01 * i, a, 0.8 + 0.1 * r.rand(), 1.25, 0.34); frond(S, r, C, 13, 0.13, 115, ("#2a6620", "#76b83e"), (0.05, 0.025), 46, 0.5)
def m_flame(S, r):
    for i in range(16): a = -34 + 68 * i / 15 + r.rand() * 8 - 4; C = stem(r, 0.022 * (i - 7.5), a, 0.95 - abs(a) * 0.006 - 0.2 * r.rand(), -0.7); C[:, 0] += 0.022 * np.sin(np.linspace(0, 9, len(C)) + i); S.tube(C, [0.006, 0.003], "#3a6a22", 4); leafy(S, r, C, 130, 0.05, 0.016, ("#2d7420", "#9ade55"), 26, 0.5)
def m_peacock(S, r):
    for i in range(6): a = -58 + 116 * i / 5 + r.rand() * 8 - 4; frond(S, r, stem(r, 0.02 * (i - 2.5), a, 0.86, 0.15), 19, 0.22, 120, ("#1f6e2c", "#6cc65a"), (0.044, 0.023), 56, 0.9)
def m_fissidens(S, r):
    for i in range(15): a = -72 + 144 * i / 14 + r.rand() * 10 - 5; C = stem(r, 0.012 * (i - 7), a, 0.66 + 0.26 * r.rand(), 0.4); S.tube(C, [0.005, 0.002], "#3a5a26", 4); leafy(S, r, C, 85, 0.105, 0.03, ("#1d5a30", "#63b25a"), 44, 0.55, True, (0.4, 1, 0.8, 0.5, 0.05))
def m_star(S, r):
    for i in range(15):
        x, y = (r.rand() - 0.5) * 0.74, 0.1 + 0.72 * r.rand() * (1 - abs((i % 5) - 2) * 0.12); S.tube([(x * 0.7, 0, -0.1), (x * 0.9, y * 0.5, -0.08), (x, y, -0.06)], 0.008, "#6a7a30", 4); k = 13; a = np.arange(k) * 2.4; R = 0.105 + 0.03 * r.rand(); S.flakes(np.tile([x, y, 0.05 * i / 15], (k, 1)), np.stack([np.cos(a), np.sin(a) * 0.75 + 0.2, 0.5 + 0.2 * np.sin(a)], 1), R, 0.034, cr_("#3f8a2a", "#a8de5c", r.rand(k)), r, 0.2, (0.5, 1, 0.85, 0.5, 0.0))
def m_riccia(S, r):
    def fork(p, a, L, k):
        q = p + V(math.sin(a) * L, math.cos(a) * L, (r.rand() - 0.5) * 0.06); S.tube([p, (p + q) / 2 + V((r.rand() - 0.5) * 0.02, 0, 0), q], [0.0105, 0.0095], tuple(cr_("#3e8a22", "#b4ec5a", 1 - k / 5 + 0.3 * r.rand())) if False else "#%02x%02x%02x" % tuple((cr_("#3e8a22", "#b0e85a", 0.9 - k / 5 + 0.25 * r.rand()) * 255).astype(int)), 5)
        if k > 0 and q[1] < 0.93 and abs(q[0]) < 0.45: [fork(q, a + sd * (0.36 + 0.25 * r.rand()), L * (0.78 + 0.2 * r.rand()), k - 1) for sd in (-1, 1)]
    for i in range(12): fork(V((i - 5.5) * 0.06, 0, 0), (i - 5.5) * 0.1, 0.24, 4)
def m_riccardia(S, r):
    for i in range(26):
        a = -78 + 156 * i / 25 + r.rand() * 12; C = stem(r, (r.rand() - 0.5) * 0.3, a, 0.42 + 0.34 * r.rand(), 0.2); leafy(S, r, C, 60, 0.1, 0.045, ("#1c4a26", "#4f8a4a"), 40, 0.35, False, (0.4, 0.8, 1.0, 1.0, 0.5)); 
def m_pellia(S, r):
    def fork(p, a, L, k):
        q = p + V(math.sin(a) * L, math.cos(a) * L, (r.rand() - 0.3) * 0.08); c = [["#2f7a30", "#46993c", "#58ad48"], ["#2a7030", "#3d8f38", "#6cc054"]][r.randint(2)]; S.blade([p, (p + q) / 2, q], 0.04, (0.8, 0.9, 1.0, 1.05, 0.9), c, None, 6, 5, 0.2, (0.008, 9), None, "#1e5a24", r.rand() * 0.1)
        if k > 0 and q[1] < 0.88 and abs(q[0]) < 0.42: [fork(q - (q - p) * 0.12, a + sd * (0.45 + 0.3 * r.rand()), L * (0.8 + 0.2 * r.rand()), k - 1) for sd in (-1, 1)]
    for i in range(7): fork(V((i - 3) * 0.08, 0, 0), (i - 3) * 0.22, 0.25, 3)
def m_minichristmas(S, r):
    for i in range(13): a = -68 + 136 * i / 12 + r.rand() * 8; frond(S, r, stem(r, 0.016 * (i - 6), a, 0.72 + 0.22 * r.rand() - abs(a) * 0.002, 0.3, 0.1), 13, 0.16, 135, ("#2f7a1c", "#9bdc4a"), (0.036, 0.02), 56, 1.0)
def m_pad(S, r):
    for i in range(28): a = -70 + 140 * r.rand(); C = stem(r, (r.rand() - 0.5) * 0.5, a, 0.4 + 0.5 * r.rand(), 0.2); C[:, 1] = np.minimum(C[:, 1], 0.96); S.tube(C, [0.005, 0.003], "#3c5a22", 4); leafy(S, r, C, 60, 0.062, 0.03, ("#2e6a1c", "#a6d64c"), 50, 0.4)
def m_red(S, r):
    for i in range(12): a = -60 + 120 * i / 11 + r.rand() * 10 - 5; frond(S, r, stem(r, 0.016 * (i - 5.5), a, 0.9 - 0.2 * r.rand(), 0.15), 13, 0.14, 115, [("#6a3a20", "#c98a4a"), ("#7a3626", "#d06a48"), ("#5e5a26", "#b8a84c")][i % 3], (0.05, 0.02), 44, 0.6, "#5a3018")
def m_cushion(S, r):
    n = 520; x = (r.rand(n) - 0.5) * 0.7; a = x * 1.3 + (r.rand(n) - 0.5) * 0.5; L = 0.5 + 0.42 * r.rand(n) - np.abs(x) * 0.35; S.flakes(np.stack([x, 0 * x, r.rand(n) * 0.2], 1), np.stack([np.sin(a), np.cos(a), 0 * a], 1), L, 0.017, cr_("#4a7a1c", "#c2dc4e", r.rand(n)), r, 0.6, (0.7, 1, 0.9, 0.6, 0.0))
def m_roots(S, r):
    for i in range(26):
        x = (r.rand() - 0.5) * 0.8; t = np.linspace(0, 1, 12); L = 0.45 + 0.5 * r.rand(); C = np.stack([x + (r.rand() - 0.5) * 0.2 * t + 0.025 * np.sin(t * 8 + i), t * L, 0 * t + r.rand() * 0.1], 1); S.tube(C, [0.009, 0.003], ["#8a6a48", "#b89a70", "#6a4a30", "#a8b070"][i % 4], 4); n = 30; P, D = along(C, n); S.flakes(P, np.stack([(r.rand(n) - 0.5) * 2, 0.5 + r.rand(n), 0 * t[:1].repeat(n)], 1), 0.04, 0.005, cr_("#8a7048", "#c0ac7c", r.rand(n)), r)

def l_bolbitis(S, r):
    C = spline([(0, 0, 0), (0.02, 0.5, 0.05), (-0.03, 1.1, 0.08), (0.02, 1.62, 0.0), (0.05, 1.96, -0.05)], 8); S.tube(C, [0.016, 0.006], "#2a3a1c", 5); n = 33; P, D = along(C, n + 3)
    for i in range(2, n + 2):
        u = i / n; sd = 1 if i % 2 else -1; L = 0.44 * (math.sin(math.pi * min(1, 0.22 + 0.8 * u)) ** 0.7) * (0.9 + 0.2 * r.rand()); a = math.radians(62 - 22 * u); d = V(sd * math.sin(a), math.cos(a), 0.06); q = P[i]; S.blade([q, q + d * L * 0.5 + V(0, 0.01, 0.02), q + d * L + V(0, 0.05, 0)], 0.062 * (1 - 0.3 * u), (0.5, 1.0, 0.85, 0.95, 0.6, 0.75, 0.3, 0.02), ("#1c4a20", "#2c6a2a", "#4a9a3c"), (6, 0.6, 0.3), 14, 7, 0.18, (0.008, 16), None, "#6aa04c", 0.01 * (i % 3), i)
def l_javafern(S, r): S.blade([(0, 0), (0.02, 0.5), (-0.02, 1.1), (0.02, 1.6), (0.0, 1.97)], 0.16, (0.08, 0.14, 0.42, 0.78, 0.95, 1.0, 0.98, 0.86, 0.6, 0.3, 0.02), ("#234f1c", "#3a7a2a", "#5a9c3c"), (13, 0.3, 0.75), 80, 21, 0.2, (0.02, 30), None, "#86b85a")
def l_vallis(S, r): S.blade([(0, 0), (0.0, 0.6), (0.0, 1.3), (0, 1.99)], 0.2, (0.85, 1.0, 1.0, 1.0, 0.97, 0.9, 0.7, 0.1), ("#4a8a28", "#7ab63c", "#a4d05c"), None, 40, 25, 0.1, (0.006, 20), None, "#c8e08a"); S.C[-1] = S.C[-1] * (0.86 + 0.24 * np.sin(S.P[-1][:, :1] * 110) ** 2)
def l_feather(S, r):
    C = spline([(0, 0, 0), (0.02, 0.7, 0), (-0.02, 1.3, 0), (0.01, 1.8, 0)], 10); S.tube(C, [0.016, 0.008], "#8ab04a", 5); n = 17; P, D = along(C, n)
    for i in range(n):
        u = i / (n - 1); R = 0.46 * (0.55 + 0.45 * math.sin(math.pi * min(1, 0.25 + 0.7 * u))) * (1 - 0.6 * max(0, u - 0.8) / 0.2); k = 9
        for j in range(k):
            a = math.pi * (j + 0.5 * r.rand()) / (k - 0.6); d = V(math.cos(a), 0.42 * abs(math.sin(a)) * (1 + u) + 0.12 + 0.6 * max(0, u - 0.7), math.sin(a) * 0.6); d /= np.linalg.norm(d); L = R * (0.8 + 0.3 * r.rand()); t = np.linspace(0, 1, 6)[:, None]; B = P[i] + d * L * t + V(0, 0.12 * L, 0) * t * t; S.tube(B, [0.004, 0.0025], "#7ab03c", 3); m = 13; q, e = along(B, m); sd = np.where(np.arange(m) % 2, 1, -1); S.flakes(q, np.stack([e[:, 0] * 0.8 - e[:, 1] * sd * 0.7, e[:, 1] * 0.8 + e[:, 0] * sd * 0.7, 0 * sd], 1), 0.05, 0.0085, cr_("#5c9a2c", "#c0e468", r.rand(m) * 0.6 + 0.4 * u), r, 0.3)
def l_fern(S, r):
    C = spline([(0, 0, 0), (0.0, 0.6, 0.05), (0.03, 1.2, 0.05), (0.0, 1.97, 0)], 10); S.tube(C, [0.014, 0.005], "#6a7a34", 5); n = 38; P, D = along(C, n + 3)
    for i in range(3, n + 3):
        u = i / (n + 3); sd = 1 if i % 2 else -1; L = 0.46 * math.sin(math.pi * min(1, 0.2 + 0.8 * u)) ** 0.8; a = math.radians(74 - 26 * u); d = V(sd * math.sin(a), math.cos(a), 0.05); t = np.linspace(0, 1, 7)[:, None]; B = P[i] + d * L * t + V(0, -0.10 * L, 0) * t * t; S.tube(B, [0.004, 0.002], "#7a9a40", 3); m = max(5, int(L * 60)); q, e = along(B, m); g = np.linspace(1, 0.35, m); w = np.where(np.arange(m) % 2, 1, -1); S.flakes(q, np.stack([e[:, 0] * 0.45 - e[:, 1] * w, e[:, 1] * 0.45 + e[:, 0] * w, 0 * g], 1), 0.052 * g, 0.026 * g, cr_("#3a7a22", "#96cc50", 0.3 * r.rand(m) + 0.6 * u), r, 0.2, (0.7, 1, 0.9, 0.6, 0.1))
def l_grass(S, r):
    n = 70
    for i in range(n):
        x = (r.rand() - 0.5) * 0.3; a = x * 2.2 + (r.rand() - 0.5) * 0.7; L = 0.6 + 0.36 * r.rand(); t = np.linspace(0, 1, 7); C = np.stack([x + np.sin(a) * L * t + 0.35 * a * L * t ** 3 * 0.6, L * t * np.cos(a * 0.8), 0 * t + r.rand() * 0.2], 1); S.blade([tuple(c) for c in C[::2]], 0.0085 + 0.004 * r.rand(), (0.8, 1, 0.9, 0.7, 0.05), [("#3a7a1e", "#5fa42c", "#a4d654"), ("#4c8c26", "#78ba38", "#c0e46c"), ("#2f6a1c", "#4c9028", "#86c046")][i % 3], None, 12, 3, 0.3)
def l_hygro(S, r): S.blade([(0, 0), (0.01, 0.35), (-0.01, 0.7), (0.0, 0.98)], 0.17, (0.1, 0.3, 0.72, 0.98, 1.0, 0.88, 0.62, 0.32, 0.03), ("#55922e", "#86c04a", "#b0dc6c"), (9, 0.35, 0.8), 60, 17, 0.16, (0.008, 14), None, "#d4ec9c")
def l_anubias(S, r): S.blade([(0, 0), (0.0, 0.35), (0.01, 0.7), (0.0, 0.985)], 0.225, (0.1, 0.55, 0.9, 1.0, 0.98, 0.85, 0.6, 0.3, 0.03), ("#256c1c", "#43a02c", "#62bc3c"), (8, 0.5, 0.75), 60, 19, 0.14, (0.006, 10), None, "#a6dc78")
def l_buce(S, r): S.blade([(0, 0), (0.02, 0.35), (-0.02, 0.7), (0.0, 0.98)], 0.15, (0.1, 0.5, 0.85, 1.0, 0.9, 0.95, 0.7, 0.4, 0.03), ("#1a4a30", "#2c6a48", "#5a6a3a"), (7, 0.5, 0.5), 60, 17, 0.2, (0.018, 22), "#cfe0c0", "#7ab08a")
def l_rotala(S, r):
    C = spline([(0, 0, 0), (0.01, 0.42, 0), (0, 0.84, 0)], 8); S.tube(C, [0.012, 0.005], "#b0564a", 5); n = 19; P, D = along(C, n)
    for i in range(n):
        u = i / (n - 1); L = 0.215 * (1 - 0.62 * u ** 3)
        for sd in (-1, 1): q = P[i] + V(0, 0, 0.02 * (i % 3)); d = V(sd * (0.95 - 0.5 * u), 0.25 + 0.7 * u, 0.2 * ((i % 2) * 2 - 1)); S.blade([tuple(q), tuple(q + d * L * 0.5), tuple(q + d * L)], 0.03, (0.3, 0.9, 1.0, 0.7, 0.05), [("#8a3a34", "#b8584a", "#e08a6a"), ("#7a4a30", "#a8683c", "#d89a5c")][i % 2] if u > 0.3 else ("#6a7a34", "#8a9a44", "#b8a85c"), None, 8, 5, 0.2)
def l_lily(S, r):
    n = 25; a = np.linspace(-math.pi / 2 + 0.13, 1.5 * math.pi - 0.13, 73); u = np.linspace(0, 1, n); R = 0.47 * (1 + 0.012 * np.sin(a * 9)); P = np.stack([np.outer(u, R * np.cos(a)), 0.5 + np.outer(u, R * np.sin(a)) + 0.0, 0.05 * np.outer(u ** 3, 1 + 0.5 * np.sin(a * 5))], -1); T = grid_tris(n, 73); N = normals(P.reshape(-1, 3), T); N *= np.sign(N[:, 2].mean()); U, A = np.meshgrid(u, a, indexing="ij"); v = np.abs(np.mod(A * 11 / math.pi + 0.5, 1) - 0.5); c = lp(hexc("#4f9630"), hexc("#7cc046"), sstep(0.2, 1, U)[..., None]); c = lp(c, hexc("#c4e48c"), (sstep(0.16, 0.0, v) * (0.75 - 0.4 * U))[..., None]); c = lp(c, hexc("#a8743c"), (sstep(0.93, 1, U) * 0.5)[..., None]); S.add(P.reshape(-1, 3), T, N, c.reshape(-1, 3))
def disc(S, r, x, y, z, R, col, tiltx=0.0): n = 10; a = np.linspace(0, 2 * math.pi, n, endpoint=False); P = np.vstack([[(x, y, z)], np.stack([x + R * np.cos(a), y + R * np.sin(a) * (1 - abs(tiltx)), z - 0.02 + 0 * a], 1)]); N = np.vstack([[(0, 0.2, 1)], np.stack([np.cos(a) * 0.5, np.sin(a) * 0.5 + 0.2, 0 * a + 1], 1)]); N /= np.linalg.norm(N, axis=1, keepdims=True); S.add(P, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], N, np.vstack([hexc(col) * 1.12, np.tile(hexc(col) * 0.86, (n, 1))]).clip(0, 1))
def l_carpet(S, r):
    for i in range(34):
        x = (r.rand() - 0.5) * 0.8; C = stem(r, x, (r.rand() - 0.5) * 50, 0.3 + 0.55 * r.rand(), 0.3); C[:, 2] = r.rand() * 0.25; S.tube(C, 0.006, "#6a9a3c", 4); P, D = along(C, 6)
        for j in range(2, 6):
            for sd in (-1, 1): disc(S, r, P[j, 0] + sd * 0.042, P[j, 1] + 0.015, C[0, 2] + 0.02 * j, 0.05 + 0.014 * r.rand(), ["#4f9a2a", "#68b436", "#86cc48", "#3f8424"][r.randint(4)], 0.35 * r.rand())
def l_ficus(S, r):
    C = spline([(0, 0, 0), (0.05, 0.35, 0), (-0.02, 0.7, 0), (0.04, 0.95, 0)], 6); S.tube(C, [0.014, 0.005], "#6a5238", 5); br = [C]
    for i in range(9): u = 0.12 + 0.09 * i; k = int(u * (len(C) - 1)); sd = 1 if i % 2 else -1; a = sd * (62 - 34 * u); B = stem(r, 0, a, 0.44 * (1.1 - 0.75 * u), 0.05); B = B + C[k]; S.tube(B, [0.007, 0.003], "#7a6242", 4); br.append(B)
    for B in br:
        n = max(6, int(np.linalg.norm(np.diff(B, axis=0), axis=1).sum() * 34)); P, D = along(B, n); sd = np.where(np.arange(n) % 2, 1, -1); S.flakes(P, np.stack([D[:, 0] * 0.6 - D[:, 1] * sd, D[:, 1] * 0.6 + D[:, 0] * sd + 0.25, 0.3 * (r.rand(n) - 0.3)], 1), 0.1 + 0.035 * r.rand(n), 0.052, cr_("#3a7420", "#b8d856", r.rand(n)), r, 0.6, (0.1, 0.8, 1.0, 0.75, 0.05))
def l_frogbit(S, r):
    for i in range(9): a = i * 2.4; d = 0.06 + 0.235 * math.sqrt(i / 8); x, y, R = d * math.cos(a), 0.5 + d * math.sin(a), 0.17 - 0.004 * i; P = V(x, y, 0.1 - 0.01 * i); n = 22; t = np.linspace(0, 2 * math.pi, n, endpoint=False); k = 6; Q = [P + V(0, 0, 0.02)]; c = [hexc("#cfe88c")]; N = [V(0, 0, 1)]; [(Q.append(P + V(R * u / k * math.cos(b), R * u / k * math.sin(b), 0.02 - 0.02 * (u / k) ** 2)), c.append(lp(hexc("#8cc850"), hexc("#4c8f2c"), (u / k) ** 1.4) * (0.92 + 0.12 * math.cos(6 * (b - a)))), N.append(V(math.cos(b) * 0.5 * u / k, math.sin(b) * 0.5 * u / k, 1))) for u in range(1, k + 1) for b in t]; T = [(0, 1 + j, 1 + (j + 1) % n) for j in range(n)] + [q for u in range(k - 1) for j in range(n) for q in ((1 + u * n + j, 1 + (u + 1) * n + j, 1 + (u + 1) * n + (j + 1) % n), (1 + u * n + j, 1 + (u + 1) * n + (j + 1) % n, 1 + u * n + (j + 1) % n))]; N = np.array(N); S.add(np.array(Q), T, N / np.linalg.norm(N, axis=1, keepdims=True), np.array(c).clip(0, 1))
def l_ivy(S, r):
    C = spline([(0, 0, 0), (0.06, 0.4, 0), (-0.05, 0.75, 0), (0.0, 0.96, 0)], 6); S.tube(C, [0.014, 0.006], "#7a9a4a", 5); P, D = along(C, 9)
    for i in range(1, 9):
        sd = 1 if i % 2 else -1; q = P[i]; a = math.radians(68 - 30 * i / 9) * sd; d = V(math.sin(a), math.cos(a), 0); L = 0.36 - 0.012 * i; st = q + d * 0.08; S.tube([q, st], 0.005, "#8aaa54", 4); S.blade([tuple(st + V(0, 0, 0.012 * i)), tuple(st + d * L * 0.5 + V(0, 0.01, 0.03 + 0.012 * i)), tuple(st + d * L + V(0, -0.02, 0.012 * i))], 0.115, (0.35, 0.95, 1.0, 0.8, 0.5, 0.2, 0.02), [("#3a7c24", "#5ca838", "#86c850"), ("#4c8c2c", "#7cba48", "#b0d870")][i % 2], (6, 0.5, 0.45), 18, 9, 0.15, (0.006, 12), None, "#c4e08c")

def sheet(kind, S=1024, only=None):
    """Lay all cells of one sheet out and take their picture."""
    names = [k for k in CELL if k[0] == kind and (only is None or k[1] in only)]; sc = bpy.context.scene; col = bpy.data.collections.new("sheet"); sc.collection.children.link(col); vis = {c.name: c.hide_render for c in sc.collection.children}; drop("sheet"); s = Sheet()
    for _, n in names:
        x0, y0, x1, y1 = [q / 8 for q in CELL[(kind, n)]]; w = 0.25; q = Sheet(); globals()[("m_" if kind == "moss" else "l_") + n](q, rn(7 + len(n))); P = np.vstack(q.P); P = P * V(w, w, w); m = 0.0035; P[:, 0] = np.clip(P[:, 0] + (x0 + x1) / 2, x0 + m, x1 - m); P[:, 1] = np.clip(P[:, 1] + y0, y0 - 0.004 if False else y0 + 0.0, y1 - m); s.add(P, np.vstack(q.T), np.vstack(q.N), np.vstack(q.C))
    ob = make_obj("sheet", np.vstack(s.P), np.vstack(s.T).astype(np.int32), np.vstack(s.N), np.vstack(s.C), kind="sheet_", srgb=True); [c.objects.unlink(ob) for c in list(ob.users_collection)]; col.objects.link(ob); bs = ob.data.materials[0].node_tree.nodes["Principled BSDF"]; bs.inputs["Roughness"].default_value = 0.6; bs.inputs["Specular IOR Level"].default_value = 0.0
    for c in sc.collection.children: c.hide_render = c != col
    cam = bpy.data.cameras.new("c"); cam.type = 'ORTHO'; cam.ortho_scale = 1.0; co = bpy.data.objects.new("c", cam); co.location = (0.5, 0.5, 5); col.objects.link(co); sc.camera = co; su = bpy.data.lights.new("l", 'SUN'); su.energy = 1.7; su.angle = 0.6; so = bpy.data.objects.new("l", su); so.rotation_euler = (math.radians(-38), math.radians(10), 0); col.objects.link(so)
    w = sc.world or bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (1, 1, 1, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.62; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'; sc.render.engine = "BLENDER_EEVEE"; sc.eevee.taa_render_samples = 16; sc.render.resolution_x = sc.render.resolution_y = S * 2; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; f = os.path.join(SHOTS, "sheet_raw.png"); sc.render.filepath = f; bpy.ops.render.render(write_still=True); sc.render.film_transparent = False
    im = bpy.data.images.load(f); a = np.empty(S * S * 16, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); a = a.reshape(S * 2, S * 2, 4); pm = a[..., :3] * a[..., 3:]; h = lambda z: (z[::2, ::2] + z[1::2, ::2] + z[::2, 1::2] + z[1::2, 1::2]) / 4; pm, al = h(pm), h(a[..., 3]); C = pm / np.maximum(al, 1e-4)[..., None]; g = C @ np.array([0.3, 0.59, 0.11]); C = np.clip((g[..., None] + (C - g[..., None]) * 1.05 - 0.015) * 1.1, 0, 1)
    # grow the colours into the gaps, or the distant mip levels get dark seams
    M = al > 0.35
    for k in (1, 1, 2, 2, 4, 8, 16):
        q = np.zeros_like(C); c = np.zeros(al.shape)
        for dx, dy in ((k, 0), (-k, 0), (0, k), (0, -k)): m = np.roll(M, (dy, dx), (0, 1)); q += np.roll(C, (dy, dx), (0, 1)) * m[..., None]; c += m
        z = ~M & (c > 0); C[z] = q[z] / c[z][:, None]; M |= z
    C[~M] = C[M].mean(0); C = np.round(C * 85) / 85 if False else C; png4(os.path.join(SOUT, "L_" + kind + ".png"), np.where((al < 0.004)[..., None], np.round(C * 32) / 32, C), al); bg = 0.35; png(os.path.join(SHOTS, "s_%s.png" % kind), C * al[..., None] + bg * (1 - al)[..., None])
    bpy.data.objects.remove(co); bpy.data.objects.remove(so); drop("sheet"); bpy.data.collections.remove(col)
    for c in sc.collection.children: c.hide_render = vis.get(c.name, False)
    return dict(tris=sum(len(t) for t in s.T), cover={n: round(float(al[int(S * CELL[(kind, n)][1] / 8):int(S * CELL[(kind, n)][3] / 8), int(S * CELL[(kind, n)][0] / 8):int(S * CELL[(kind, n)][2] / 8)].mean()), 2) for _, n in names})
